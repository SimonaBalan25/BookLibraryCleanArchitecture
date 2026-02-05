using BookLibraryCleanArchitecture.Domain.BookAggregate;
using FluentValidation;


namespace BookLibraryCleanArchitecture.Application.Books.Commands.UpdateBook
{
    public class UpdateBookCommandValidator : AbstractValidator<UpdateBookCommand>
    {
        public UpdateBookCommandValidator()
        {
            RuleFor(b => b.bookDto.Title).NotEmpty().WithMessage("{PropertyName} is required")
                .NotNull()
                .MaximumLength(50).WithMessage($"{nameof(Book.Title)} must not exceed 50 characters");
            RuleFor(b => b.bookDto.ISBN).NotEmpty().WithMessage($"{nameof(Book.ISBN)} is required")
                .NotNull();
            RuleFor(b => b.bookDto.Publisher).NotEmpty().WithMessage($"{nameof(Book.Publisher)} is required")
                .NotNull();
            RuleFor(b => b.bookDto.ReleaseYear).NotEmpty().WithMessage($"{nameof(Book.ReleaseYear)} is required")
                .NotNull()
                .GreaterThan(0).WithMessage($"{nameof(Book.ReleaseYear)} must be greater than 0");
            RuleFor(b => b.bookDto.Genre).NotEmpty().WithMessage($"{nameof(Book.Genre)} is required")
                .NotNull();
            RuleFor(b => b.bookDto.Status).NotNull().WithMessage($"{nameof(Book.Status)} is required");
            RuleFor(b => b.bookDto.NumberOfCopies).NotNull().WithMessage($"{nameof(Book.NumberOfCopies)} is required")
                .NotNull()
                .GreaterThan(0).WithMessage($" must be greater than 0");
            RuleFor(b => b.bookDto.LoanedQuantity)
                .NotNull()
                .GreaterThanOrEqualTo(0).WithMessage($"Invalid loaned quantity");
            RuleFor(b => b.bookDto.NumberOfPages).NotEmpty().WithMessage($"{nameof(Book.NumberOfPages)} is required")
                .NotNull()
                .GreaterThan(0).WithMessage($"Invalid number of pages");
        }
    }
}
