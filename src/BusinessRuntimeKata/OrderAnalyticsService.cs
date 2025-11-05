using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace BusinessRuntimeKata
{
    /// <summary>
    /// 订单分析服务（带有刻意缺陷，用于训练运行时异常治理）
    /// </summary>
    public class OrderAnalyticsService
    {
        
        public int GetCustomerNameLength(Customer? customer)
        {
            if (customer is null || string.IsNullOrEmpty(customer.Name))
                return 0;
            return customer.Name.Length;
        }

       
        public Product GetItemByIndex(Product[] products, int index)
        {
            Guards.NotNull(products, nameof(products));
            Guards.InRange(index, 0, products.Length - 1, nameof(index));
            return products[index];
        }

       
        public double CalculateAverageOrderValue(int totalAmount, int orderCount)
        {
            if (orderCount == 0)
                return double.NaN;
            return (double)totalAmount / orderCount;
        }

        // ROUND 4: 市场报告拉取
        public async Task<string> FetchMarketReportAsync(IReportClient client, string region, TimeSpan timeout)
        {
           
            using var cts = new CancellationTokenSource();
            var t = client.GetReportAsync(region, cts.Token);
            if (timeout.TotalMilliseconds < 10)
                cts.Cancel();
            return await t;
        }

        // ROUND 5: 并行处理批次订单（竞争条件）
        private int _processedOrders = 0;
        public void ProcessBatchOrders(int batchCount)
        {
            
            Parallel.For(0, batchCount, _ => { _processedOrders = _processedOrders + 1; });
        }

        public int GetProcessedCount() => _processedOrders;
    }

    public record Customer(string Name);
    public record Product(string Sku, decimal Price);

    public interface IReportClient
    {
        Task<string> GetReportAsync(string region, CancellationToken ct);
    }

    public class FakeReportClient : IReportClient
    {
        private readonly Dictionary<string,int> _delaysMs;
        private readonly Dictionary<string,string> _payloads;

        public FakeReportClient(Dictionary<string,int>? delaysMs = null, Dictionary<string,string>? payloads = null)
        {
            _delaysMs = delaysMs ?? new();
            _payloads = payloads ?? new();
        }

        public async Task<string> GetReportAsync(string region, CancellationToken ct)
        {
            int delay = _delaysMs.TryGetValue(region, out var d) ? d : 1000;
            await Task.Delay(delay, ct);
            return _payloads.TryGetValue(region, out var p) ? p : "{}";
        }
    }
}