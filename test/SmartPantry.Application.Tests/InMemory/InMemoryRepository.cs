using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Auditing;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace SmartPantry.InMemory;

/// <summary>
/// Repositorio en memoria para las pruebas unitarias: guarda las entidades en una lista, sin base de
/// datos ni EF Core. Así los Domain Services y los AppServices se prueban controlando su dependencia
/// de persistencia. Los índices únicos y las claves foráneas son de la base: esas reglas se prueban
/// en SmartPantry.EntityFrameworkCore.Tests.
/// </summary>
public class InMemoryRepository<TEntity, TKey> : IRepository<TEntity, TKey>
    where TEntity : class, IEntity<TKey>
{
    private readonly List<TEntity> _items;
    private readonly IAuditPropertySetter _auditPropertySetter;

    public InMemoryRepository(
        InMemoryDataStore store,
        IAsyncQueryableExecuter asyncExecuter,
        IAuditPropertySetter auditPropertySetter)
    {
        _items = store.ItemsOf<TEntity>();
        AsyncExecuter = asyncExecuter;
        _auditPropertySetter = auditPropertySetter;
    }

    public IAsyncQueryableExecuter AsyncExecuter { get; }

    public bool? IsChangeTrackingEnabled => null;

    public string? EntityName { get; set; }

    public string ProviderName => "InMemory";

    public void SetEntityName(string? entityName) => EntityName = entityName;

    // ---------- Lectura ----------

    public Task<IQueryable<TEntity>> GetQueryableAsync() => Task.FromResult(_items.AsQueryable());

    public IQueryable<TEntity> WithDetails() => _items.AsQueryable();

    public IQueryable<TEntity> WithDetails(params Expression<Func<TEntity, object>>[] propertySelectors) => _items.AsQueryable();

    public Task<IQueryable<TEntity>> WithDetailsAsync() => GetQueryableAsync();

    public Task<IQueryable<TEntity>> WithDetailsAsync(params Expression<Func<TEntity, object>>[] propertySelectors) => GetQueryableAsync();

    public Task<TEntity?> FindAsync(Expression<Func<TEntity, bool>> predicate, bool includeDetails = true, CancellationToken cancellationToken = default)
        => Task.FromResult(_items.AsQueryable().SingleOrDefault(predicate));

    public async Task<TEntity> GetAsync(Expression<Func<TEntity, bool>> predicate, bool includeDetails = true, CancellationToken cancellationToken = default)
        => await FindAsync(predicate, includeDetails, cancellationToken) ?? throw new EntityNotFoundException(typeof(TEntity));

    public Task<TEntity?> FindAsync(TKey id, bool includeDetails = true, CancellationToken cancellationToken = default)
        => Task.FromResult(_items.SingleOrDefault(e => e.Id!.Equals(id)));

    public async Task<TEntity> GetAsync(TKey id, bool includeDetails = true, CancellationToken cancellationToken = default)
        => await FindAsync(id, includeDetails, cancellationToken) ?? throw new EntityNotFoundException(typeof(TEntity), id);

    public Task<List<TEntity>> GetListAsync(bool includeDetails = false, CancellationToken cancellationToken = default)
        => Task.FromResult(_items.ToList());

    public Task<List<TEntity>> GetListAsync(Expression<Func<TEntity, bool>> predicate, bool includeDetails = false, CancellationToken cancellationToken = default)
        => Task.FromResult(_items.AsQueryable().Where(predicate).ToList());

    public Task<long> GetCountAsync(CancellationToken cancellationToken = default)
        => Task.FromResult((long)_items.Count);

    public Task<List<TEntity>> GetPagedListAsync(int skipCount, int maxResultCount, string sorting, bool includeDetails = false, CancellationToken cancellationToken = default)
        => Task.FromResult(_items.Skip(skipCount).Take(maxResultCount).ToList());

    // ---------- Escritura ----------

    // Como hace ABP al guardar con EF Core: fecha y usuario de creación en las entidades auditadas.
    public Task<TEntity> InsertAsync(TEntity entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        _auditPropertySetter.SetCreationProperties(entity);
        _items.Add(entity);
        return Task.FromResult(entity);
    }

    public async Task InsertManyAsync(IEnumerable<TEntity> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        foreach (var entity in entities)
        {
            await InsertAsync(entity, autoSave, cancellationToken);
        }
    }

    // Las entidades se guardan por referencia: los cambios ya están en la lista.
    public Task<TEntity> UpdateAsync(TEntity entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        _auditPropertySetter.SetModificationProperties(entity);
        return Task.FromResult(entity);
    }

    public Task UpdateManyAsync(IEnumerable<TEntity> entities, bool autoSave = false, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task DeleteAsync(TEntity entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        _items.Remove(entity);
        return Task.CompletedTask;
    }

    public Task DeleteManyAsync(IEnumerable<TEntity> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        foreach (var entity in entities.ToList())
        {
            _items.Remove(entity);
        }

        return Task.CompletedTask;
    }

    public Task DeleteAsync(Expression<Func<TEntity, bool>> predicate, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        _items.RemoveAll(predicate.Compile().Invoke);
        return Task.CompletedTask;
    }

    public Task DeleteDirectAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
        => DeleteAsync(predicate, cancellationToken: cancellationToken);

    public async Task DeleteAsync(TKey id, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        var entity = await FindAsync(id, cancellationToken: cancellationToken);
        if (entity != null)
        {
            _items.Remove(entity);
        }
    }

    public Task DeleteManyAsync(IEnumerable<TKey> ids, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        var idList = ids.ToList();
        _items.RemoveAll(e => idList.Contains(e.Id));
        return Task.CompletedTask;
    }
}

/// <summary>Las listas de entidades de una prueba, compartidas por todos los repositorios del mismo tipo.</summary>
public class InMemoryDataStore
{
    private readonly Dictionary<Type, object> _lists = new();

    public List<TEntity> ItemsOf<TEntity>()
    {
        lock (_lists)
        {
            if (!_lists.TryGetValue(typeof(TEntity), out var list))
            {
                list = new List<TEntity>();
                _lists[typeof(TEntity)] = list;
            }

            return (List<TEntity>)list;
        }
    }
}
