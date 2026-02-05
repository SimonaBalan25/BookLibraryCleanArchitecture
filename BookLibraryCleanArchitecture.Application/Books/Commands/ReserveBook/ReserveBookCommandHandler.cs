using AutoMapper;
using BookLibraryCleanArchitecture.Domain.BookAggregate;
using BookLibraryCleanArchitecture.Domain.BookAggregate.Entities;
using BookLibraryCleanArchitecture.Domain.Contracts.Persistence;
using BookLibraryCleanArchitecture.Shared.Errors.General;
using CSharpFunctionalExtensions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BookLibraryCleanArchitecture.Application.Books.Commands.ReserveBook
{
    public class ReserveBookCommandHandler : IRequestHandler<ReserveBookCommand, Result<bool>>
    {
        private readonly IReaderRepository _readerRepository;
        private readonly IWriterRepository _writerRepository;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<ReserveBookCommandHandler> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public ReserveBookCommandHandler(IReaderRepository readerRepository, IWriterRepository writerRepository,
            IMapper mapper, IUserRepository userRepository, IUnitOfWork unitOfWork,
            ILogger<ReserveBookCommandHandler> logger)
        {
            _readerRepository = readerRepository;
            _writerRepository = writerRepository;
            _mapper = mapper;
            _userRepository = userRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<Result<bool>> Handle(ReserveBookCommand command, CancellationToken cancellationToken)
        {
            var dbBook = (await _readerRepository.FindAsync<Book>(cancellationToken, b => b.Id == command.BookId))
                .FirstOrDefault();
            if (dbBook is null)
            {
                throw new BusinessException("error.book.notexists", "Selected book was not found in the system");
            }

            var user = (await _userRepository.FindAsync(cancellationToken, u => u.Id == command.AppUserId))
                .FirstOrDefault();

            if (!(await dbBook.CanReserveAsync(user)).Allowed)
            {
                throw new BusinessException("error.book.notavailable", "Selected book is not registered to have been reserved");
            }

            //try: reserve book
            try
            {
                await _unitOfWork.BeginTransactionAsync();
                //add record in Reservations table
                await _writerRepository.AddAsync<Reservation>(new Reservation
                {
                    UserId = command.AppUserId,
                    BookId = command.BookId,
                    ReservedDate = DateTime.Now,
                    Status = ReservationStatus.Active
                },
                    cancellationToken);

                //add record in the WaitingList table
                var existingUsersInTheWaitingListForBook = (await _readerRepository.FindReadOnlyAsync<WaitingList>(cancellationToken, wl => wl.BookId.Equals(command.BookId))).ToList();
                await _writerRepository.AddAsync(new WaitingList { UserId = command.AppUserId, BookId = command.BookId, DateCreated = DateTime.Now, Position = existingUsersInTheWaitingListForBook.Count + 1 }, cancellationToken);
                await _writerRepository.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackAsync();
                throw;
            }
        }
    }
}
