using AutoMapper;
using BookLibraryCleanArchitecture.Application.Entities.Common;
using BookLibraryCleanArchitecture.Application.Entities.DataTransferObjects;
using BookLibraryCleanArchitecture.Application.Extensions;
using BookLibraryCleanArchitecture.Domain.BookAggregate;
using BookLibraryCleanArchitecture.Domain.Contracts.Persistence;
using BookLibraryCleanArchitecture.Domain.Contracts.Services;
using BookLibraryCleanArchitecture.Shared;
using CSharpFunctionalExtensions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;

namespace BookLibraryCleanArchitecture.Application.Books.Queries.GetBooksBySearchCriteria
{
    public class GetBooksBySearchCriteriaQueryHandler :
        IRequestHandler<GetBooksBySearchCriteriaQuery, Result<PagedResponse<BookDto>>>
    {
        private readonly IReaderRepository _repository;
        private readonly IMapper _mapper;
        private readonly IDistributedCache _cacheService;

        public GetBooksBySearchCriteriaQueryHandler(IReaderRepository repository, IMapper mapper,
            IDistributedCache cacheService)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _mapper = mapper;
            _cacheService = cacheService;
        }

        public async Task<Result<PagedResponse<BookDto>>> Handle(GetBooksBySearchCriteriaQuery query, CancellationToken cancellationToken)
        {
            // Create a cache key based on query parameters
            var cacheKey = $"books-page-{query.PageIndex}-size-{query.PageSize}-query-" + 
                    string.Join("-", query.Filters.Select(x => $"{x.Key}:{x.Value}"));

            var cacheOptions = new DistributedCacheEntryOptions()
               .SetAbsoluteExpiration(TimeSpan.FromMinutes(20))
               .SetSlidingExpiration(TimeSpan.FromMinutes(2));

            
            var result = await _cacheService.GetOrSetAsync(cacheKey,
                async () =>
                {
                    // Fetch data from the database
                    var books = await _repository.Query<Book>().ToListAsync(cancellationToken);
                    var filteredBooks = _mapper.Map<List<BookDto>>(books).AsQueryable();
                    return (await filteredBooks.CreatePagedReponseAsync(query.PageIndex, query.PageSize, query.SortColumn, query.SortDirection, query.Filters));
                },
                cacheOptions)!;
            

            return result;
        }
    }
}
