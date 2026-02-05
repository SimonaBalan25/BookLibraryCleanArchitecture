using BookLibraryCleanArchitecture.Application.Entities.DataTransferObjects;
using CSharpFunctionalExtensions;
using MediatR;


namespace BookLibraryCleanArchitecture.Application.Books.Commands.UpdateBook
{
    public record UpdateBookCommand(BookDto bookDto) : IRequest<Result<bool>>;
}
