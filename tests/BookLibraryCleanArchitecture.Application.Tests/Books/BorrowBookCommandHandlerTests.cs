

using BookLibraryCleanArchitecture.Application.Books.Commands.BorrowBook;
using BookLibraryCleanArchitecture.Domain.BookAggregate;
using BookLibraryCleanArchitecture.Domain.BookAggregate.Entities;
using BookLibraryCleanArchitecture.Domain.Contracts.Persistence;
using BookLibraryCleanArchitecture.Domain.UserAggregate;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Linq.Expressions;

namespace BookLibraryCleanArchitecture.Application.Tests.Books.BorrowBookCommandHandlerTests
{
    [TestClass]
    public class BorrowBookCommandHandlerTests
    {
        private Mock<IReaderRepository> _readerRepositoryMock;
        private Mock<IUserRepository> _userRepositoryMock;
        private Mock<IWriterRepository> _writerRepositoryMock;
        private Mock<IUnitOfWork> _unitOfWorkMock;
        private Mock<ILogger<BorrowBookCommandHandler>> _loggerMock;

        private BorrowBookCommandHandler _handler;

        [TestInitialize]
        public void Initialize()
        {
            _readerRepositoryMock = new Mock<IReaderRepository>();
            _userRepositoryMock = new Mock<IUserRepository>();
            _writerRepositoryMock = new Mock<IWriterRepository>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _loggerMock = new Mock<ILogger<BorrowBookCommandHandler>>();
            _handler = new BorrowBookCommandHandler(
                _readerRepositoryMock.Object,
                _userRepositoryMock.Object,
                _writerRepositoryMock.Object,
                _unitOfWorkMock.Object,
                _loggerMock.Object);
        }

        [TestMethod]
        public async Task BorrowBookIsSuccessful_WhenBookAndUserExistAndCanBorrow()
        {
            // Arrange
            var userId = Guid.NewGuid().ToString();
            
            var book = Book.Create(1, "Test Book", "272-282-181", "Publisher's", 1990, "Fiction", BookStatus.Available, 3, 2, 300);
            var user = ApplicationUser.Create("First-name", "Last-name", "new-user", "new.user@domain.com", new DateTime(2000, 12, 02), UserStatus.Active, "str Aleea Principala, no 12");
            var command = new BorrowBookCommand(1, user.Id);
            BookLoan loan = BookLoan.Create(book.Id, user.Id, DateTime.UtcNow, null, DateTime.Now.AddDays(10), LoanStatus.Active);
            _readerRepositoryMock.Setup(r => r.FindAsync<Book>(It.IsAny<CancellationToken>(), 
                    It.IsAny<Expression<Func<Book, bool>>>(),
                    It.IsAny<Func<IQueryable<Book>,IOrderedQueryable<Book>>>(),
                    It.IsAny<Func<IQueryable<Book>, IIncludableQueryable<Book, object>>>()))
                .ReturnsAsync(new List<Book> { book }.AsQueryable());
            _userRepositoryMock.Setup(u => u.FindAsync(It.IsAny<CancellationToken>(), 
                    It.IsAny<Expression<Func<ApplicationUser, bool>>>(),
                    It.IsAny<Func<IQueryable<ApplicationUser>, IOrderedQueryable<ApplicationUser>>>(),
                    It.IsAny<Func<IQueryable<ApplicationUser>, IIncludableQueryable<ApplicationUser, object>>>()))
                .ReturnsAsync(new List<ApplicationUser> { user }.AsQueryable());
            _writerRepositoryMock.Setup(w => w.AddAsync<BookLoan>(It.IsAny<BookLoan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(loan);
            _writerRepositoryMock.Setup(w => w.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);   
            _unitOfWorkMock.Setup(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            _unitOfWorkMock.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(1, result.Value);
            _writerRepositoryMock.Verify(w => w.AddAsync(It.Is<BookLoan>(l => l.UserId == user.Id && l.BookId== book.Id), It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
