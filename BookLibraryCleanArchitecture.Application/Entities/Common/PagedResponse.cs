namespace BookLibraryCleanArchitecture.Application.Entities.Common
{
    public class PagedResponse<T>
    {
        public List<T> Rows { get; set; } = new();

        public int TotalItems { get; set; }
    }
}
