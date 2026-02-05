using Moq;
using AutoMapper;
using Microsoft.Extensions.Logging;
using BookLibraryCleanArchitecture.Application.Books.Commands.CreateBook;
using BookLibraryCleanArchitecture.Domain.Contracts.Persistence;
using BookLibraryCleanArchitecture.Application.Entities.DataTransferObjects;
using BookLibraryCleanArchitecture.Domain.BookAggregate;
using AutoFixture;
using BookLibraryCleanArchitecture.Application.Tests.Factories;
using BookLibraryCleanArchitecture.Domain.BookAggregate.Entities;
using MockQueryable;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using BookLibraryCleanArchitecture.Shared.Errors.General;

namespace BookLibraryCleanArchitecture.Application.Tests.Books.CreateBookCommandHandlerTests
{

    [TestClass]
    public class CreateBookCommandHandlerTests
    {
        private Mock<IMapper> _mapperMock;
        private Mock<ILogger<CreateBookCommandHandler>> _loggerMock;
        private Mock<IWriterRepository> _writerRepoMock;
        private Mock<IReaderRepository> _readerRepoMock;
        private CreateBookCommandHandler _handler;

        [TestInitialize]
        public void Initialize()
        {
            _mapperMock = new Mock<IMapper>();
            _loggerMock = new Mock<ILogger<CreateBookCommandHandler>>();
            _writerRepoMock = new Mock<IWriterRepository>();
            _readerRepoMock = new Mock<IReaderRepository>();

            _handler = new CreateBookCommandHandler(_mapperMock.Object, _loggerMock.Object, _writerRepoMock.Object, _readerRepoMock.Object);
        }

        [TestMethod]
        public async Task Handle_ShouldReturnBookDto_WhenValid()
        {
            // Arrange
            var book = Book.Create(0, "Title", "ISBN", "Publisher", 2023, "Genre", BookStatus.Available, 1, 0, 100);

            var fixture = new Fixture().RegisterFixture().RemoveCircularPathError();
            var bookDto = fixture.Build<BookDto>().
                With(b => b.Id, 0).
                With(b => b.Title, "Title").
                With(b => b.ISBN, "ISBN").
                With(b => b.Publisher, "Publisher").
                With(b => b.ReleaseYear, 2023).
                With(b => b.Genre, "Genre").
                With(b => b.Status, BookStatus.Available).
                With(b => b.NumberOfPages, 100).
                With(b => b.NumberOfCopies, 1).
                With(b => b.LoanedQuantity, 0).
                Create();

            /*var config = new MapperConfiguration(cfg =>
            {
                cfg.ShouldMapMethod = _ => false;
                cfg.AddProfile<MappingProfile>();
            });
            var mapper = config.CreateMapper();*/

            var command = new CreateBookCommand(bookDto, new List<int> { 1 });

            _mapperMock.Setup(m => m.Map<Book>(It.IsAny<BookDto>())).Returns(book);
            _mapperMock.Setup(m => m.Map<BookDto>(It.IsAny<Book>())).Returns(bookDto);
            _writerRepoMock.Setup(w => w.AddAsync(book, It.IsAny<CancellationToken>())).ReturnsAsync(book);
            _writerRepoMock.Setup(w => w.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
            var authors = new List<Author>
        {
            Author.Create(1, "Author1", "Romania"),
            Author.Create(2, "author2", "North Ireland")
        };

            var mockAuthors = authors.AsQueryable().BuildMock();
            _readerRepoMock.Setup(r => r.Query<Author>()).Returns(mockAuthors);

            // Simulate validation success
            // If you use an extension for ValidateAsync, you may need to mock it or use a real validator
            var handler = new CreateBookCommandHandler(_mapperMock.Object, _loggerMock.Object, _writerRepoMock.Object, _readerRepoMock.Object);

            // Act
            var result = await handler.Handle(command, CancellationToken.None);

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual("Title", result.Value.Title);
        }

        [TestMethod]
        public async Task Handle_ShouldThrowValidationException_WhenSomeAuthorsNotFound()
        {
            // Arrange
            var bookDto = new BookDto
            {
                Id = 0,
                Title = "Test Book",
                ISBN = "1234567890",
                Publisher = "Test Publisher",
                ReleaseYear = 2023,
                Genre = "Test Genre",
                Status = BookStatus.Available,
                NumberOfCopies = 1,
                LoanedQuantity = 0,
                NumberOfPages = 100
            };

            var authorIds = new List<int> { 1, 2 }; // Command requests 2 authors

            // Only one author exists in the "database"
            var authorsInDb = new List<Author>
        {
            Author.Create(1, "Author1", "Country1")
        }.AsQueryable().BuildMock();

            _readerRepoMock.Setup(r => r.Query<Author>()).Returns(authorsInDb);

            _mapperMock.Setup(m => m.Map<Book>(It.IsAny<BookDto>()))
                .Returns(Book.Create(0, "Test Book", "1234567890", "Test Publisher", 2023, "Test Genre", BookStatus.Available, 1, 0, 100));

            var command = new CreateBookCommand(bookDto, authorIds);

            // Act & Assert
            await Assert.ThrowsExceptionAsync<ValidationException>(async () =>
            {
                await _handler.Handle(command, CancellationToken.None);
            });
        }

        [TestMethod]
        public async Task Handle_ShouldLogAndRethrow_WhenRepositoryThrowsException()
        {
            // Arrange
            var bookDto = new BookDto
            {
                Id = 0,
                Title = "Test Book",
                ISBN = "1234567890",
                Publisher = "Test Publisher",
                ReleaseYear = 2023,
                Genre = "Test Genre",
                Status = BookStatus.Available,
                NumberOfCopies = 1,
                LoanedQuantity = 0,
                NumberOfPages = 100
            };

            var authorIds = new List<int> { 1 };
            var authorsInDb = new List<Author>
        {
            Author.Create(1, "Author1", "Country1")
        }.AsQueryable().BuildMock();

            _mapperMock.Setup(m => m.Map<Book>(It.IsAny<BookDto>()))
                .Returns(Book.Create(0, "Test Book", "1234567890", "Test Publisher", 2023, "Test Genre", BookStatus.Available, 1, 0, 100));
            _readerRepoMock.Setup(r => r.Query<Author>()).Returns(authorsInDb);

            // Simulate exception on AddAsync
            _writerRepoMock.Setup(w => w.AddAsync(It.IsAny<Book>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Simulated DB error"));

            var command = new CreateBookCommand(bookDto, authorIds);

            // Act & Assert
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(async () =>
            {
                await _handler.Handle(command, CancellationToken.None);
            });

            // Optionally verify that logger was called
            _loggerMock.Verify(
                l => l.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Exception when trying to create the book")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((state, exception) => true)),
                Times.Once);
        }
    }
}
