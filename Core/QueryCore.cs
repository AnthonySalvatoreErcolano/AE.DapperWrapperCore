using AE.DapperWrapperCore.ConnectionFactory;
using AE.DapperWrapperCore.Core.Interfaces;
using AE.OperationResultLibrary.Core;
using Dapper;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace AE.DapperWrapperCore.Core
{
    public abstract class QueryCore:IQueryCore
    {
        protected readonly IDbConnectionFactory _connectionFactory;

        protected QueryCore(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public virtual Task<OperationResult<IEnumerable<T>>> ExecuteQueryAsync<T>(string sql, DynamicParameters? parameters = null) =>  ExecuteQueryInternalAsync(connection => connection.QueryAsync<T>(sql, parameters));
        public virtual async Task<OperationResult<IEnumerable<TResult>>> ExecuteQueryAsync<T,TResult>(string sql, DynamicParameters? parameters, Func<T, TResult> map)
        {
            var result = await ExecuteQueryInternalAsync(connection => connection.QueryAsync<T>(sql, parameters));
            if (!result.IsSuccess || result.IsNullOrEmpty) 
                return new OperationResult<IEnumerable<TResult>>(null, result.ResponseText, result.Value);

            return new OperationResult<IEnumerable<TResult>>(result.Item1.Select(map).ToList(),"Success",
            ResponseValue.Success);
        } 
        public virtual  Task<OperationResult<IEnumerable<TResult>>> ExecuteJoinAsync<T1, T2, TResult>(string sql, DynamicParameters parameters, Func<T1, T2, TResult> map, string splitOn) => ExecuteQueryInternalAsync(connection => connection.QueryAsync(sql, map, parameters, splitOn: splitOn));
        public virtual Task<OperationResult<IEnumerable<TResult>>> ExecuteJoinAsync<T1, T2, T3, TResult>(string sql, DynamicParameters parameters, Func<T1, T2, T3, TResult> map, string splitOn) => ExecuteQueryInternalAsync(connection => connection.QueryAsync(sql, map, parameters, splitOn: splitOn));
        public virtual Task<OperationResult<IEnumerable<TResult>>> ExecuteJoinAsyncQueryAsync<T1, T2, T3, T4, TResult>(string sql, DynamicParameters parameters, Func<T1, T2, T3, T4, TResult> map, string splitOn) => ExecuteQueryInternalAsync(connection => connection.QueryAsync(sql, map, parameters, splitOn: splitOn));

        public virtual async Task<OperationResult<IEnumerable<T1>, IEnumerable<T2>>> ExecuteMultiQueryAsync<T1, T2>(string sql,DynamicParameters? parameters = null)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();
                using var multi = await connection.QueryMultipleAsync(sql, parameters);

                var first = multi.Read<T1>().ToList();
                var second = multi.Read<T2>().ToList();

                return new OperationResult<IEnumerable<T1>, IEnumerable<T2>>(first, second, "No exceptions", ResponseValue.Success);
            }
            catch (Exception ex)
            {
                return new OperationResult<IEnumerable<T1>, IEnumerable<T2>>(null, null, "No exceptions", ResponseValue.Failed);
            }
        }
        public virtual async Task<OperationResult<IEnumerable<T1>, IEnumerable<T2>, IEnumerable<T3>>> ExecuteQueryMultipleAsync<T1, T2, T3>( string sql, DynamicParameters? parameters = null)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();
                using var multi = await connection.QueryMultipleAsync(sql, parameters);

                var first = multi.Read<T1>().ToList();
                var second = multi.Read<T2>().ToList();
                var third = multi.Read<T3>().ToList();

                return new OperationResult<IEnumerable<T1>, IEnumerable<T2>, IEnumerable<T3>>(first, second, third,"No exceptions", ResponseValue.Success);
            }
            catch (Exception ex)
            {
                return new OperationResult<IEnumerable<T1>, IEnumerable<T2>, IEnumerable<T3>>(null, null, null, "No exceptions", ResponseValue.Success);
            }
        }

        private async Task<OperationResult<IEnumerable<TResult>>> ExecuteQueryInternalAsync<TResult>(Func<IDbConnection, Task<IEnumerable<TResult>>> queryFunc)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();
                var list = (await queryFunc(connection)).ToList();
                return new OperationResult<IEnumerable<TResult>>(list,"No exceptions",ResponseValue.Success);
            }
            catch (Exception ex)
            {
                return new OperationResult<IEnumerable<TResult>>(null, ex.Message, ResponseValue.Failed);
            }
        }
    }
}
