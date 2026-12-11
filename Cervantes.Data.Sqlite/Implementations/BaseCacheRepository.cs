using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Cervantes.Data.Sqlite.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace Cervantes.Data.Sqlite.Implementations;

public abstract class BaseCacheRepository<T, TDbContext>(
    INrsDbContextFactory<TDbContext> contextFactory,
    IMemoryCache memoryCache,
    IDbSettings settings) : IBaseCacheRepository<T>
    where T : class, ITimestamp, IHasId
    where TDbContext : DbContext
{
    private readonly string _cacheKey = $"ALL_CACHE_{typeof(T).Name.ToUpper()}";

    public void ClearCache() => memoryCache.Remove(_cacheKey);

    public async Task<List<T>> GetAllItems()
    {
        if (memoryCache.Get<List<T>>(_cacheKey) is { } cachedItems)
            return cachedItems;

        await using var context = contextFactory.CreateDbContextAsync(settings.ConnectionString);
        var items = await GetItemsFromDBSet(context.Set<T>());

        var options = new MemoryCacheEntryOptions()
            .SetSlidingExpiration(TimeSpan.FromMinutes(5))
            .SetAbsoluteExpiration(DateTime.Now.AddMinutes(60));

        memoryCache.Set(_cacheKey, items, options);
        return items;
    }

    public async Task InsertOrUpdate(T item, bool clearCache = true)
    {
        await using var context = contextFactory.CreateDbContextAsync(settings.ConnectionString);
        var allItems = await GetAllItems();

        if (item is ITags { Tags: not null } tagsItem)
            tagsItem.Tags = NormalizeTags(tagsItem.Tags);

        if (allItems.Exists(x => x.StandardizedId == item.StandardizedId))
        {
            item.UpdateTimestamp = DateTime.UtcNow;
            context.Set<T>().Update(item);
        }
        else
        {
            item.InsertTimestamp = DateTime.UtcNow;
            context.Set<T>().Add(item);
        }

        await context.SaveChangesAsync();
        if (clearCache)
        {
            ClearCache();
        }
    }

    public async Task InsertOrUpdate(List<T> items, bool clearCache = true)
    {
        await using var context = contextFactory.CreateDbContextAsync(settings.ConnectionString);
        var allItems = await GetAllItems();

        foreach (var item in items)
        {
            if (item is ITags { Tags: not null } tagsItem)
                tagsItem.Tags = NormalizeTags(tagsItem.Tags);

            if (allItems.Exists(x => x.StandardizedId == item.StandardizedId))
            {
                item.UpdateTimestamp = DateTime.UtcNow;
                context.Set<T>().Update(item);
            }
            else
            {
                item.InsertTimestamp = DateTime.UtcNow;
                context.Set<T>().Add(item);
            }
        }

        await context.SaveChangesAsync();

        if (clearCache)
        {
            ClearCache();
        }
    }

    public async Task<T?> GetItem(int id)
    {
        var allItems = await GetAllItems();
        return GetItemImplemented(allItems, id);
    }

    public async Task InsertBulk(List<T> items, bool clearCache = true)
    {
        await using var context = contextFactory.CreateDbContextAsync(settings.ConnectionString);
        foreach (var item in items)
        {
            if (item is ITags { Tags: not null } tagsItem)
                tagsItem.Tags = NormalizeTags(tagsItem.Tags);
            item.InsertTimestamp = DateTime.UtcNow;
            context.Set<T>().Add(item);
        }
        await context.SaveChangesAsync();
        if (clearCache)
            ClearCache();
    }

    public async Task DeleteItems(List<T> items, bool clearCache = true)
    {
        await using var context = contextFactory.CreateDbContextAsync(settings.ConnectionString);
        context.Set<T>().RemoveRange(items);
        await context.SaveChangesAsync();
        if (clearCache)
            ClearCache();
    }

    public async Task DeleteById(int id) => await DeleteByIds([id]);

    public async Task DeleteByIds(List<int> ids)
    {
        await using var context = contextFactory.CreateDbContextAsync(settings.ConnectionString);
        var allItems = await GetAllItems();
        var deleteItems = allItems.Where(x => ids.Contains(x.StandardizedId)).ToList();

        context.Set<T>().RemoveRange(deleteItems);
        await context.SaveChangesAsync();
        ClearCache();
    }

    protected async Task ExecuteDeleteWhere(Expression<Func<T, bool>> predicate)
    {
        await using var context = contextFactory.CreateDbContextAsync(settings.ConnectionString);
        await context.Set<T>().Where(predicate).ExecuteDeleteAsync();
        ClearCache();
    }

    protected virtual async Task<List<T>> GetItemsFromDBSet(DbSet<T> dbSet) =>
        await dbSet.ToListAsync();

    protected virtual T? GetItemImplemented(List<T> allItems, int id) =>
        allItems.FirstOrDefault(x => x.StandardizedId == id);

    protected string NormalizeTags(string tags)
    {
        if (string.IsNullOrEmpty(tags))
            return string.Empty;

        var hashSet = new HashSet<string>();
        var split = tags.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        foreach (var tag in split)
        {
            var normalized = tag.Trim().ToLower();
            if (!string.IsNullOrEmpty(normalized))
                hashSet.Add(normalized);
        }

        return string.Join(' ', hashSet);
    }
}
