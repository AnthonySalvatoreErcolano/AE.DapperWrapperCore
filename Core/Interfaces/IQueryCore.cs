using AE.OperationResultLibrary.Core;
using Dapper;
using System;
using System.Collections.Generic;
using System.Text;

namespace AE.DapperWrapperCore.Core.Interfaces
{
    public interface IQueryCore
    {
        public Task<OperationResult<IEnumerable<T>>> ExecuteQueryAsync<T>(string sql, DynamicParameters? parameters = null);

        public  Task<OperationResult<IEnumerable<TResult>>> ExecuteJoinAsync<T1, T2, TResult>(string sql, DynamicParameters parameters, Func<T1, T2, TResult> map, string splitOn);
        public Task<OperationResult<IEnumerable<TResult>>> ExecuteJoinAsync<T1, T2, T3, TResult>(string sql, DynamicParameters parameters, Func<T1, T2, T3, TResult> map, string splitOn);
        public Task<OperationResult<IEnumerable<TResult>>> ExecuteJoinAsyncQueryAsync<T1, T2, T3, T4, TResult>(string sql, DynamicParameters parameters, Func<T1, T2, T3, T4, TResult> map, string splitOn);

        public Task<OperationResult<IEnumerable<T1>, IEnumerable<T2>>> ExecuteMultiQueryAsync<T1, T2>(string sql, DynamicParameters? parameters = null);
        public Task<OperationResult<IEnumerable<T1>, IEnumerable<T2>, IEnumerable<T3>>> ExecuteQueryMultipleAsync<T1, T2, T3>(string sql, DynamicParameters? parameters = null);
        

    }
}
