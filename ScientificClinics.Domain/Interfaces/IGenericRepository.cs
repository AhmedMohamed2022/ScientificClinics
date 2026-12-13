using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Domain.Interfaces
{
    public interface IGenericRepository<T> where T : class
    {
        IEnumerable<T> GetAll(Expression<Func<T, bool>> filter);
        Task<(IEnumerable<T> Items, int TotalCount)> GetPagedAsync(int pageNumber, int pageSize);
        Task<IEnumerable<T>> FindWithIncludesAsync(Expression<Func<T, bool>> predicate, params Expression<Func<T, object>>[] includes);
        T GetById(int id);
        void Add(T entity);
        void Update(T entity);
        void Delete(T entity);
        public Task<IDbContextTransaction> BeginTransactionAsync();
        public void Commit(IDbContextTransaction trans);
        public void Rollback(IDbContextTransaction trans);
    }
}
