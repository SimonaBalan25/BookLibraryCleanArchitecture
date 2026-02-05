using BookLibraryCleanArchitecture.Domain.BookAggregate;
using BookLibraryCleanArchitecture.Domain.BookAggregate.Entities;
using BookLibraryCleanArchitecture.Domain.UserAggregate;

namespace BookLibraryCleanArchitecture.Domain.Tests
{
    [TestClass]
    public sealed class BookTests
    {
        [TestMethod]
        public async Task CanBorrowAsync_ReturnsFalse_WhenUserIsBlocked()
        {
            // Arrange
            var book = Book.Create(1, "Test", "ISBN", "Publisher", 2020, "Genre", BookStatus.Available, 2, 0, 100);
            var user = ApplicationUser.Create("First", "Last", "user", "user@email.com", DateTime.Now, UserStatus.Blocked, "address");

            // Act
            var result = await book.CanBorrowAsync(user);

            // Assert
            Assert.IsFalse(result.Allowed);
            Assert.AreEqual("User is set on blocked, he cannot do any loan !", result.Reason);
        }

        [TestMethod]
        public async Task CanBorrowAsync_ReturnsFalse_WhenBookIsLost()
        {
            // Arrange
            var book = Book.Create(1, "Test", "ISBN", "Publisher", 2020, "Genre", BookStatus.Lost, 2, 0, 100);
            var user = ApplicationUser.Create("First", "Last", "user", "user@email.com", DateTime.Now, UserStatus.Active, "address");

            // Act
            var result = await book.CanBorrowAsync(user);

            // Assert
            Assert.IsFalse(result.Allowed);
            Assert.AreEqual("The book is reported to be lost.", result.Reason);
        }

        [TestMethod]
        public async Task CanBorrowAsync_ReturnsFalse_WhenUserAlreadyBorrowedBook()
        {
            // Arrange
            var book = Book.Create(1, "Test", "ISBN", "Publisher", 2020, "Genre", BookStatus.Available, 2, 0, 100);
            var user = ApplicationUser.Create("First", "Last", "user", "user@email.com", DateTime.Now, UserStatus.Active, "address");
            var loan = BookLoan.Create(book.Id, user.Id, DateTime.Now, null, DateTime.Now.AddDays(10), LoanStatus.Active);
            //typeof(Book)
            //    .GetField("_loans", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            //    .GetValue(book) is ;
            //List<BookLoan> loansList=new List<BookLoan>();
            //loansList.Add(loan);
            book.AddLoan(loan);

            // Act
            var result = await book.CanBorrowAsync(user);

            // Assert
            Assert.IsFalse(result.Allowed);
            Assert.AreEqual("The book is already borrowed by this user, he cannot borrow it again !", result.Reason);
        }

        [TestMethod]
        public async Task CanBorrowAsync_ReturnsFalse_WhenNotEnoughCopies()
        {
            // Arrange
            var book = Book.Create(1, "Test", "ISBN", "Publisher", 2020, "Genre", BookStatus.Available, 1, 1, 100);
            var user = ApplicationUser.Create("First", "Last", "user", "user@email.com", DateTime.Now, UserStatus.Active, "address");
            var reservation = Reservation.Create(user.Id, book.Id, DateTime.Now, ReservationStatus.Active);
            //typeof(Book)
            //    .GetField("_reservations", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            //    .GetValue(book) is 
            List<Reservation> reservationsList=new List<Reservation>();
            reservationsList.Add(reservation);

            // Act
            var result = await book.CanBorrowAsync(user);

            // Assert
            Assert.IsFalse(result.Allowed);
            Assert.AreEqual("Book cannot be borrowed, since all the copies are already given.", result.Reason);
        }

        [TestMethod]
        public async Task CanBorrowAsync_ReturnsFalse_WhenUserHasMaxBooksBorrowed()
        {
            // Arrange
            var book = Book.Create(1, "Test", "ISBN", "Publisher", 2020, "Genre", BookStatus.Available, 5, 0, 100);
            var user = ApplicationUser.Create("First", "Last", "user", "user@email.com", DateTime.Now, UserStatus.Active, "address");
            var loan1 = BookLoan.Create(2, user.Id, DateTime.Now, null, DateTime.Now.AddDays(10), LoanStatus.Active);
            var loan2 = BookLoan.Create(3, user.Id, DateTime.Now, null, DateTime.Now.AddDays(10), LoanStatus.Active);
            var loan3 = BookLoan.Create(4, user.Id, DateTime.Now, null, DateTime.Now.AddDays(10), LoanStatus.Active);
            //typeof(Book)
            //    .GetField("_loans", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            //    .GetValue(book) is
            List<BookLoan> loansList=new List<BookLoan>();
            book.AddLoan(loan1);
            book.AddLoan(loan2);
            book.AddLoan(loan3);

            // Act
            var result = await book.CanBorrowAsync(user);

            // Assert
            Assert.IsFalse(result.Allowed);
            Assert.AreEqual("User has already 3 books borrowed, it's the maximum number in a certain time.", result.Reason);
        }

        [TestMethod]
        public async Task CanBorrowAsync_ReturnsTrue_WhenAllConditionsMet()
        {
            // Arrange
            var book = Book.Create(1, "Test", "ISBN", "Publisher", 2020, "Genre", BookStatus.Available, 2, 0, 100);
            var user = ApplicationUser.Create("First", "Last", "user", "user@email.com", DateTime.Now, UserStatus.Active, "address");

            // Act
            var result = await book.CanBorrowAsync(user);

            // Assert
            Assert.IsTrue(result.Allowed);
            Assert.IsNull(result.Reason);
        }
    }
}
