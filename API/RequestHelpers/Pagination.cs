namespace API.RequestHelpers;

public class Pagination<T>(int pageIndex, int pageSize, int count, IReadOnlyList<T> data)
{
    public int PageIndex { get; set; } = pageSize;
    public int PageSize { get; set; } = pageIndex;
    public int Count { get; set; } = count;
    public IReadOnlyList<T> Data { get; set; } = data;
}