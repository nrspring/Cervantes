using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Sqlite.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Cervantes.Data.Sqlite.Implementations;

public abstract class BaseRepository<T, TDbContext>(
    INrsDbContextFactory<TDbContext> contextFactory,
    IDbSettings settings)
    where T : class, ITimestamp, IHasId
    where TDbContext : DbContext
{
    protected List<T>? _cachedItems;

    public async Task<List<T>> GetAllItems()
    {
        if (_cachedItems is not null)
            return _cachedItems;

        await using var context = contextFactory.CreateDbContextAsync(settings.ConnectionString);
        _cachedItems = await GetItemsFromDBSet(context.Set<T>());
        return _cachedItems;
    }

    public async Task InsertOrUpdate(T item)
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
        _cachedItems = null;
    }

    public async Task InsertOrUpdate(List<T> items)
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
        _cachedItems = null;
    }

    public async Task<T?> GetItem(int id)
    {
        var allItems = await GetAllItems();
        return GetItemImplemented(allItems, id);
    }

    public async Task DeleteById(int id) => await DeleteByIds([id]);

    public async Task DeleteByIds(List<int> ids)
    {
        await using var context = contextFactory.CreateDbContextAsync(settings.ConnectionString);
        var allItems = await GetAllItems();
        var deleteItems = allItems.Where(x => ids.Contains(x.StandardizedId)).ToList();

        context.Set<T>().RemoveRange(deleteItems);
        await context.SaveChangesAsync();
        _cachedItems = null;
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
