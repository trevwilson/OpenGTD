namespace OpenGTD.Features.Contexts;

public interface IContextService
{
    Task<List<Context>> GetActiveContextsAsync();
    Task<List<Context>> GetAllAsync();
    Task<Context?> GetByIdAsync(Guid id);
    Task<Context> CreateAsync(Context input);
    Task<Context> UpdateAsync(Guid id, Context input);
    Task DeleteAsync(Guid id);
}
