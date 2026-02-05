using AutoMapper;
using BookLibraryCleanArchitecture.Application.Extensions;
using BookLibraryCleanArchitecture.Domain.BookAggregate;
using BookLibraryCleanArchitecture.Domain.Contracts.Persistence;
using BookLibraryCleanArchitecture.Domain.Contracts.Services;
using BookLibraryCleanArchitecture.Shared.Errors.General;
using CSharpFunctionalExtensions;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;


namespace BookLibraryCleanArchitecture.Application.Books.Commands.UpdateBook
{
    public class UpdateBookCommandHandler : IRequestHandler<UpdateBookCommand, Result<bool>>
    {
        private IMapper _mapper;
        private ILogger<UpdateBookCommandHandler> _logger;
        private IWriterRepository _writerRepository;
        private IReaderRepository _readerRepository;
        private readonly IDistributedCache _cacheService;
        private readonly IConnectionMultiplexer _redis;

        public UpdateBookCommandHandler(IMapper mapper,
            ILogger<UpdateBookCommandHandler> logger,
            IWriterRepository writerRepository,
            IReaderRepository readerRepository,
            IDistributedCache cacheService,
            IConnectionMultiplexer redis)
        {
            _mapper = mapper;
            _logger = logger;
            _writerRepository = writerRepository;
            _readerRepository = readerRepository;
            _cacheService = cacheService;
            _redis = redis;
        }

        public async Task<Result<bool>> Handle(UpdateBookCommand command, CancellationToken cancellationToken)
        {
            // Validate the command
            Result<bool, ValidationException> validationResult = await command.ValidateAsync(new UpdateBookCommandValidator(), cancellationToken);
            if (!validationResult.IsFailure)
            {
                throw validationResult.Error;
            }

            var dbBook = _mapper.Map<Book>(command.bookDto);                
            await _writerRepository.UpdateAsync<Book>(dbBook, cancellationToken);
            await _writerRepository.SaveChangesAsync(cancellationToken);

            await _cacheService.InvalidateByPrefixAsync(_redis, "books-page-");
            return Result.Success(true);
        }
    }
}
