using BookLibraryCleanArchitecture.Domain.BookAggregate.Entities;
using BookLibraryCleanArchitecture.Domain.BookAggregate.Events;
using BookLibraryCleanArchitecture.Domain.Common;
using BookLibraryCleanArchitecture.Domain.UserAggregate;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Net;
using System.Text.Json.Serialization;

namespace BookLibraryCleanArchitecture.Domain.BookAggregate
{
    public class Book : AuditableAggregate
    {
        private const int MaxNumberOfBooksToReserve = 3;
        private const int MaxNumberOfBooksToBorrow = 3;
        private readonly IList<Author> _authors = new List<Author>();
        private readonly IList<BookLoan> _loans = new List<BookLoan>();
        private readonly IList<Reservation> _reservations = new List<Reservation>();
        private readonly IList<WaitingList> _waitingList = new List<WaitingList>();
        private readonly IList<AuthorBook> _authorBooks = new List<AuthorBook>();

        [Key]
        [Required]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public string ISBN { get; private set; }
        public string Title { get; private set; }
        public string Publisher { get; private set; }

        public int ReleaseYear { get; private set; }

        public string Genre { get; private set; }

        public BookStatus Status { get; private set; }

        public int NumberOfCopies { get; private set; }

        public int LoanedQuantity { get; private set; }

        public int NumberOfPages { get; private set; }

        [Timestamp]
        public byte[] Version { get; private set; }

        public virtual IReadOnlyList<Author> Authors => _authors.ToList();

        [JsonIgnore, NotMapped]
        public virtual IReadOnlyList<AuthorBook> BookAuthors => _authorBooks.ToList();

        public virtual IReadOnlyList<BookLoan> Loans => _loans.ToList();

        public virtual IReadOnlyList<Reservation> Reservations => _reservations.ToList();

        public virtual IReadOnlyList<WaitingList> WaitingList => _waitingList.ToList();

        private Book() { } // for ef core

        private Book(int id, string title, string isbn, string publisher, int releaseYear, string genre, 
            BookStatus status, int noOfCopies, int loanedQuantity, int noOfPages)
        {
            Id = id;
            Title = title;
            ISBN = isbn;
            Publisher = publisher;
            ReleaseYear = releaseYear;
            Genre = genre;
            Status = status;
            NumberOfCopies = noOfCopies;
            LoanedQuantity = loanedQuantity;
            NumberOfPages = noOfPages;
        }

        public static Book Create(int id, string title, string isbn, string publisher,
            int releaseYear, string genre, BookStatus status, int noOfCopies, int loanedQuantity, int noOfPages)
        {
            Book book = new(id, title, isbn, publisher, releaseYear, genre, status, noOfCopies, loanedQuantity, noOfPages);
            book.AddDomainEvent(new BookCreatedEvent(book));
            return book;
        }

        public void AddAuthor(Author author)
        {
            _authors.Add(author);
            author.AddBook(this);
        }

        public async Task<CanProcessBookResponse> CanReserveAsync(ApplicationUser user)
        {
            if (user.Status == UserStatus.Blocked)
            {
                return new CanProcessBookResponse(false, "User is blocked.");
            }

            if (Status == BookStatus.Lost)
            {
                return new CanProcessBookResponse(false, "The book is reported to be lost.");
            }

            var reservedBooksCount = _reservations.Where(r => r.UserId.Equals(user.Id) && r.Status.Equals(ReservationStatus.Active)).Count();
            if (reservedBooksCount >= MaxNumberOfBooksToReserve)
            {
                return new CanProcessBookResponse(false, "User cannot reserve any book, since he already has reserved 3 books.");
            }

            var checkIfSameBookIsLoaned = _loans.FirstOrDefault(l => l.UserId.Equals(user.Id) && l.BookId.Equals(Id)) != null;
            if (checkIfSameBookIsLoaned)
            {
                return new CanProcessBookResponse (false, "User has already loaned this book, he cannot reserve it again");
            }

            return new CanProcessBookResponse(true);
        }

        public async Task<CanProcessBookResponse> CanBorrowAsync(ApplicationUser appUser)
        {
            //check user status, if he is blocked, he cannot loan any book
            if (appUser.Status == UserStatus.Blocked)
            {
                return new CanProcessBookResponse(false, "User is set on blocked, he cannot do any loan !");
            }

            //if the book is reported to be lost, then he cannot loan it
            if (Status == BookStatus.Lost)
            {
                return new CanProcessBookResponse(false, "The book is reported to be lost.");
            }

            //if user already loaned it, he cannot loan it again
            if (_loans.Where(l => l.UserId.Equals(appUser.Id) && l.BookId.Equals(Id) && !l.Status.Equals(LoanStatus.Finalized)).Count() > 0)
            {
                return new CanProcessBookResponse(false, "The book is already borrowed by this user, he cannot borrow it again !");
            }

            //if there aren't enough copies, user cannot borrow that book
            var bookReservations = _reservations.Where(r => r.BookId.Equals(Id) && r.Status.Equals(ReservationStatus.Active)).Count();
            var enoughCopies = LoanedQuantity + bookReservations < NumberOfCopies;
            if (!enoughCopies)
            {
                return new CanProcessBookResponse(false, "Book cannot be borrowed, since all the copies are already given.");
            }

            //if user has already 3 books borrowed, he cannot borrow anymore until he returns 1 at least
            var booksBorrowedByUser = _loans.Where(l => l.UserId.Equals(appUser.Id) && l.Status.Equals(LoanStatus.Active)).Select(l2 => l2.BookId).ToList();
            if (booksBorrowedByUser.Count >= MaxNumberOfBooksToBorrow)
            {
                return new CanProcessBookResponse(false, "User has already 3 books borrowed, it's the maximum number in a certain time.");
            }

            return new CanProcessBookResponse(true);
        }

        public async Task<bool> CanRenewAsync(int bookId, string appUserId)
        {
            var existingLoan = _loans.FirstOrDefault(loan => loan.UserId.Equals(appUserId) && loan.BookId.Equals(bookId) && loan.Status.Equals(LoanStatus.Active));

            //check there are available book copies
            var dbActiveReservations = _reservations.Where(r => r.BookId.Equals(bookId) && r.Status.Equals(ReservationStatus.Active)).ToList();

            return existingLoan != null &&
                existingLoan.ReturnedDate == null &&
                NumberOfCopies - LoanedQuantity > dbActiveReservations.Count();
        }

        public async Task<CanProcessBookResponse> CanReturnAsync(int bookId, string appUserId)
        {
            var selectedLoan = _loans.FirstOrDefault(loan => loan.BookId.Equals(bookId) && loan.UserId.Equals(appUserId) && !loan.Status.Equals(LoanStatus.Finalized));
            return new CanProcessBookResponse(selectedLoan != null, "There is no loan registered with this book & user");
        }

        public void Borrow()
        {
            this.LoanedQuantity++;
        }

        public void AddLoan(BookLoan loan)
        {
            _loans.Add(loan);
        }

        public void Return()
        {
            this.LoanedQuantity--;
        }
    }

    public enum BookStatus
    {
        Available = 0,
        Lost=1
    }

    public class CanProcessBookResponse
    {
        public bool Allowed { get; set; }
        public string? Reason { get; set; }

        public CanProcessBookResponse(bool allowed, string? reason = null)
        {
            Allowed = allowed;
            Reason = reason;
        }
    }
}
