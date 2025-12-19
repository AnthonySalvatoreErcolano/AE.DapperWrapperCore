using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace AE.DapperWrapperCore.ConnectionFactory
{
    public interface IDbConnectionFactory
    {
        IDbConnection CreateConnection();
    }
}
