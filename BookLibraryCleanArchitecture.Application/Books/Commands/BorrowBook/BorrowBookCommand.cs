using CSharpFunctionalExtensions;
using MediatR;

namespace BookLibraryCleanArchitecture.Application.Books.Commands.BorrowBook
{
     public record BorrowBookCommand(int BookId, string AppUserId) : IRequest<Result<int>>;
}
