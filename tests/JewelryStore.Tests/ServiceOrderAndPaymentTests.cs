using Xunit;
using JewelryStore.Tests.Fakes;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Services.Implementations;

namespace JewelryStore.Tests;

public sealed class ServiceOrderAndPaymentTests
{
    private static (
        ServiceOrderService OrderService,
        ServicePaymentService PaymentService,
        AccountingPeriodService PeriodService,
        InMemoryServicePaymentRepository PaymentRepo) CreateSut()
    {
        var orderRepo = new InMemoryServiceOrderRepository();
        var paymentRepo = new InMemoryServicePaymentRepository();
        var catalog = new FakeServiceCatalogProvider();
        var periodRepo = new InMemoryAccountingPeriodRepository();
        var periodService = new AccountingPeriodService(periodRepo, NoopUnitOfWork.Instance);
        var orderService = new ServiceOrderService(orderRepo, paymentRepo, catalog, periodService, NoopUnitOfWork.Instance);
        var paymentService = new ServicePaymentService(orderRepo, paymentRepo, periodService, NoopUnitOfWork.Instance);
        return (orderService, paymentService, periodService, paymentRepo);
    }

    [Fact]
    public async Task CreateServiceOrder_ValidRequest_CalculatesTotalsAndCreatesPrepaymentReceipt()
    {
        var (orderService, _, _, paymentRepo) = CreateSut();

        var result = await orderService.CreateAsync(TestActors.SalesStaff, new CreateServiceOrderRequest
        {
            VoucherDate = new DateOnly(2026, 12, 18),
            CustomerName = "Trần Thị Bình",
            CustomerPhone = "+84 912 333 444",
            PaymentMethod = PaymentMethods.BankTransfer,
            Lines =
            [
                new()
                {
                    ServiceTypeId = "DV001", // 50,000 * 2 = 100,000
                    ExtraCost = 0m,
                    Quantity = 2,
                    PrepaidAmount = 50_000m,
                    DeliveryDate = new DateOnly(2026, 12, 20)
                },
                new()
                {
                    ServiceTypeId = "DV003", // (100,000 + 50,000) * 1 = 150,000
                    ExtraCost = 50_000m,
                    Quantity = 1,
                    PrepaidAmount = 100_000m,
                    DeliveryDate = new DateOnly(2026, 12, 21)
                }
            ]
        });

        Assert.True(result.Ok);
        Assert.NotNull(result.Data);
        Assert.Equal("PDV0001", result.Data.VoucherId);
        Assert.Equal("0912333444", result.Data.CustomerPhone);
        Assert.Equal(250_000m, result.Data.TotalAmount);
        Assert.Equal(150_000m, result.Data.TotalPrepaid);
        Assert.Equal(100_000m, result.Data.TotalRemaining);
        Assert.Equal(VoucherApprovalStatuses.Pending, result.Data.ApprovalStatus);
        Assert.Equal(ServiceProgressStatuses.InProgress, result.Data.ProgressStatus);

        Assert.Single(paymentRepo.Payments);
        Assert.Equal(PaymentKinds.Prepayment, paymentRepo.Payments[0].PaymentKind);
        Assert.Equal(150_000m, paymentRepo.Payments[0].Amount);
    }

    [Fact]
    public async Task CreateServiceOrder_PrepaymentBelowMinimumPercent_FailsPerQD6()
    {
        var (orderService, _, _, _) = CreateSut();

        var result = await orderService.CreateAsync(TestActors.SalesStaff, new CreateServiceOrderRequest
        {
            VoucherDate = new DateOnly(2026, 12, 18),
            CustomerName = "Nguyễn Văn An",
            CustomerPhone = "0901111222",
            Lines =
            [
                new()
                {
                    ServiceTypeId = "DV005", // 120,000 -> min 50% = 60,000
                    ExtraCost = 0m,
                    Quantity = 1,
                    PrepaidAmount = 50_000m,
                    DeliveryDate = new DateOnly(2026, 12, 20)
                }
            ]
        });

        Assert.False(result.Ok);
        Assert.Contains("tối thiểu", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateServiceOrder_ManagerCannotCreateVoucherEvenIfPermissionPresent()
    {
        var (orderService, _, _, _) = CreateSut();

        var result = await orderService.CreateAsync(TestActors.ManagerWithForgedCreatePerm, new CreateServiceOrderRequest
        {
            VoucherDate = new DateOnly(2026, 12, 18),
            CustomerName = "Nguyễn Văn An",
            CustomerPhone = "0901111222",
            Lines =
            [
                new()
                {
                    ServiceTypeId = "DV001",
                    Quantity = 1,
                    PrepaidAmount = 50_000m,
                    DeliveryDate = new DateOnly(2026, 12, 19)
                }
            ]
        });

        Assert.False(result.Ok);
    }

    [Fact]
    public async Task CollectPayment_SupportsAdditionalAndRemaining_BlocksOverpayment()
    {
        var (orderService, paymentService, _, _) = CreateSut();

        var created = await orderService.CreateAsync(TestActors.SalesStaff, new CreateServiceOrderRequest
        {
            VoucherDate = new DateOnly(2026, 12, 18),
            CustomerName = "Võ Thanh Hà",
            CustomerPhone = "0909888777",
            Lines =
            [
                new()
                {
                    ServiceTypeId = "DV003", // 100,000 + 100,000 = 200,000
                    ExtraCost = 100_000m,
                    Quantity = 1,
                    PrepaidAmount = 100_000m,
                    DeliveryDate = new DateOnly(2026, 12, 22)
                }
            ]
        });
        Assert.True(created.Ok);

        // Thu bổ sung 40,000 (còn 60,000)
        var additional = await paymentService.CollectPaymentAsync(TestActors.SalesStaff, new CollectServicePaymentRequest
        {
            ServiceVoucherId = created.Data!.VoucherId,
            ServiceLineId = 1,
            PaymentDate = new DateOnly(2026, 12, 19),
            Amount = 40_000m,
            PaymentMethod = PaymentMethods.Cash
        });
        Assert.True(additional.Ok);
        Assert.Equal(PaymentKinds.Additional, additional.Data!.PaymentKind);

        // Chặn thu vượt số còn lại (60,000)
        var overpay = await paymentService.CollectPaymentAsync(TestActors.SalesStaff, new CollectServicePaymentRequest
        {
            ServiceVoucherId = created.Data.VoucherId,
            ServiceLineId = 1,
            PaymentDate = new DateOnly(2026, 12, 20),
            Amount = 70_000m,
            PaymentMethod = PaymentMethods.Cash
        });
        Assert.False(overpay.Ok);

        // Thu phần còn lại đúng 60,000
        var finalPay = await paymentService.CollectPaymentAsync(TestActors.SalesStaff, new CollectServicePaymentRequest
        {
            ServiceVoucherId = created.Data.VoucherId,
            ServiceLineId = 1,
            PaymentDate = new DateOnly(2026, 12, 20),
            Amount = 60_000m,
            PaymentMethod = PaymentMethods.BankTransfer
        });
        Assert.True(finalPay.Ok);
        Assert.Equal(PaymentKinds.Remaining, finalPay.Data!.PaymentKind);

        var updatedOrder = await orderService.GetByIdAsync(created.Data.VoucherId);
        Assert.Equal(200_000m, updatedOrder!.TotalCollected);
        Assert.Equal(0m, updatedOrder.TotalRemaining);
    }

    [Fact]
    public async Task DeliverAndRevertLine_FollowsQD10AndQD11Rules()
    {
        var (orderService, _, _, _) = CreateSut();

        var created = await orderService.CreateAsync(TestActors.SalesStaff, new CreateServiceOrderRequest
        {
            VoucherDate = new DateOnly(2026, 12, 18),
            CustomerName = "Lê Minh Châu",
            CustomerPhone = "0933444555",
            Lines =
            [
                new()
                {
                    ServiceTypeId = "DV001",
                    Quantity = 1,
                    PrepaidAmount = 50_000m,
                    DeliveryDate = new DateOnly(2026, 12, 19)
                }
            ]
        });

        var voucherId = created.Data!.VoucherId;

        // Chưa duyệt -> không được bàn giao
        var deliverBeforeApprove = await orderService.DeliverLineAsync(TestActors.SalesStaff, new DeliverServiceLineRequest
        {
            VoucherId = voucherId,
            LineId = 1,
            ActionDate = new DateOnly(2026, 12, 19)
        });
        Assert.False(deliverBeforeApprove.Ok);

        // Quản lý duyệt phiếu
        var approved = await orderService.ApproveAsync(TestActors.Manager, voucherId);
        Assert.True(approved.Ok);

        // Bàn giao -> phiếu tự chuyển Hoàn thành
        var delivered = await orderService.DeliverLineAsync(TestActors.SalesStaff, new DeliverServiceLineRequest
        {
            VoucherId = voucherId,
            LineId = 1,
            ActionDate = new DateOnly(2026, 12, 19)
        });
        Assert.True(delivered.Ok);
        Assert.Equal(ServiceProgressStatuses.Completed, delivered.Data!.ProgressStatus);

        // NV bán hàng không được chuyển ngược Đã giao -> Chưa giao
        var staffRevert = await orderService.RevertLineStatusAsync(TestActors.SalesStaff, new RevertServiceLineRequest
        {
            VoucherId = voucherId,
            LineId = 1,
            ActionDate = new DateOnly(2026, 12, 19),
            Reason = "Khách yêu cầu chỉnh lại"
        });
        Assert.False(staffRevert.Ok);

        // Quản lý chuyển ngược nhưng thiếu lý do -> chặn
        var managerNoReason = await orderService.RevertLineStatusAsync(TestActors.Manager, new RevertServiceLineRequest
        {
            VoucherId = voucherId,
            LineId = 1,
            ActionDate = new DateOnly(2026, 12, 19),
            Reason = "   "
        });
        Assert.False(managerNoReason.Ok);

        // Quản lý chuyển ngược có lý do -> thành công, phiếu quay lại Chưa hoàn thành
        var managerRevert = await orderService.RevertLineStatusAsync(TestActors.Manager, new RevertServiceLineRequest
        {
            VoucherId = voucherId,
            LineId = 1,
            ActionDate = new DateOnly(2026, 12, 19),
            Reason = "Nhân viên bấm nhầm dòng bàn giao"
        });
        Assert.True(managerRevert.Ok);
        Assert.Equal(ServiceProgressStatuses.InProgress, managerRevert.Data!.ProgressStatus);
        Assert.Equal(ServiceLineStatuses.NotDelivered, managerRevert.Data.Lines[0].LineStatus);
    }

    [Fact]
    public async Task LockedPeriod_BlocksCreatingServiceOrder()
    {
        var (orderService, _, periodService, _) = CreateSut();

        var locked = await periodService.ChangeStatusAsync(TestActors.Manager, new ChangePeriodStatusRequest
        {
            Year = 2026,
            Month = 11,
            TargetStatus = AccountingPeriodStatuses.Locked
        });
        Assert.True(locked.Ok);

        var createInLockedMonth = await orderService.CreateAsync(TestActors.SalesStaff, new CreateServiceOrderRequest
        {
            VoucherDate = new DateOnly(2026, 11, 15),
            CustomerName = "Phạm Văn Tùng",
            CustomerPhone = "0988777666",
            Lines =
            [
                new()
                {
                    ServiceTypeId = "DV001",
                    Quantity = 1,
                    PrepaidAmount = 50_000m,
                    DeliveryDate = new DateOnly(2026, 11, 20)
                }
            ]
        });

        Assert.False(createInLockedMonth.Ok);
        Assert.Contains("đã khóa", createInLockedMonth.Message, StringComparison.OrdinalIgnoreCase);
    }
}
