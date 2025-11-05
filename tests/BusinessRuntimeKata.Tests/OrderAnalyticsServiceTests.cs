using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace BusinessRuntimeKata.Tests
{
    /// <summary>
    /// 业务化断言：不修改测试用例，通过业务视角检验运行时健壮性。
    /// 每轮使用 [Trait("Category","RoundX")] 进行分组运行。
    /// </summary>
    public class OrderAnalyticsServiceTests
    {
        private OrderAnalyticsService NewSut() => new OrderAnalyticsService();

        // ========== ROUND 1: 客户资料缺失（NullReference） ==========
        [Trait("Category","Round1")]
        [Fact(DisplayName = "Round1/客户名缺失时服务不抛异常，并返回长度=0")]
        public void GetCustomerNameLength_MissingProfile_ShouldNotThrowAndReturnZero()
        {
            var sut = NewSut();
            var ex = Record.Exception(() => sut.GetCustomerNameLength(null));
            Assert.Null(ex); // 业务要求：对缺失档案进行温和处理
            Assert.Equal(0, sut.GetCustomerNameLength(new BusinessRuntimeKata.Customer(null!)));
        }

        // ========== ROUND 2: 库存索引越界（IndexOutOfRange） ==========
        [Trait("Category","Round2")]
        [Fact(DisplayName = "Round2/索引合法时应返回对应商品")]
        public void GetItemByIndex_ValidIndex_ShouldReturnProduct()
        {
            var sut = NewSut();
            var items = new[] { new Product("A", 10m), new Product("B", 20m), new Product("C", 30m) };
            Assert.Equal("A", sut.GetItemByIndex(items, 0).Sku);
            Assert.Equal("C", sut.GetItemByIndex(items, 2).Sku);
        }

        [Trait("Category","Round2")]
        [Theory(DisplayName = "Round2/索引越界应抛 ArgumentOutOfRangeException")]
        [InlineData(-1)]
        [InlineData(3)]
        public void GetItemByIndex_OutOfRange_ShouldThrowArgumentOutOfRange(int index)
        {
            var sut = NewSut();
            var items = new[] { new Product("A", 10m), new Product("B", 20m), new Product("C", 30m) };
            Assert.Throws<ArgumentOutOfRangeException>(() => sut.GetItemByIndex(items, index));
        }

        // ========== ROUND 3: 订单均价（DivideByZero） ==========
        [Trait("Category","Round3")]
        [Fact(DisplayName = "Round3/订单数为0时返回 NaN，避免除零")]
        public void CalculateAverageOrderValue_CountZero_ShouldReturnNaN()
        {
            var sut = NewSut();
            var result = sut.CalculateAverageOrderValue(totalAmount: 100, orderCount: 0);
            Assert.True(double.IsNaN(result));
        }

        [Trait("Category","Round3")]
        [Theory(DisplayName = "Round3/正常情况下为双精度平均值")]
        [InlineData(10,2,5.0)]
        [InlineData(3,2,1.5)]
        public void CalculateAverageOrderValue_NormalCases_ShouldReturnDoubleDivision(int totalAmount, int orderCount, double expected)
        {
            var sut = NewSut();
            Assert.Equal(expected, sut.CalculateAverageOrderValue(totalAmount, orderCount), precision: 5);
        }

        // ========== ROUND 4: 市场报告（Timeout） ==========
        [Trait("Category","Round4")]
        [Fact(DisplayName = "Round4/慢速区域应在超时门限内以 TimeoutException 失败")]
        public async Task FetchMarketReportAsync_SlowRegion_ShouldTimeout()
        {
            var delays = new Dictionary<string,int>{{"APAC-slow", 1500}};
            var payloads = new Dictionary<string,string>{{"APAC-slow","report"} };
            var client = new FakeReportClient(delays, payloads);
            var sut = NewSut();
            await Assert.ThrowsAsync<TimeoutException>(async () =>
                await sut.FetchMarketReportAsync(client, "APAC-slow", TimeSpan.FromMilliseconds(200)));
        }

        [Trait("Category","Round4")]
        [Fact(DisplayName = "Round4/快速区域应在时限内返回报告内容")]
        public async Task FetchMarketReportAsync_FastRegion_ShouldReturnPayload()
        {
            var delays = new Dictionary<string,int>{{"EU-fast", 50}};
            var payloads = new Dictionary<string,string>{{"EU-fast","ok"} };
            var client = new FakeReportClient(delays, payloads);
            var sut = NewSut();
            var result = await sut.FetchMarketReportAsync(client, "EU-fast", TimeSpan.FromMilliseconds(500));
            Assert.Equal("ok", result);
        }

        // ========== ROUND 5: 并行批处理（竞争条件） ==========
        [Trait("Category","Round5")]
        [Fact(DisplayName = "Round5/并行批处理后应达到确定性计数")]
        public void ProcessBatchOrders_Parallel_ShouldBeDeterministic()
        {
            var sut = NewSut();
            int perWorker = 10_000;
            System.Threading.Tasks.Parallel.For(0, 8, _ => sut.ProcessBatchOrders(perWorker));
            Assert.Equal(8 * perWorker, sut.GetProcessedCount());
        }
    }
}