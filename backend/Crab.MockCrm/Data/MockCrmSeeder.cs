using Crab.MockCrm.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Crab.MockCrm.Data;

public sealed class MockCrmSeeder
{
    // All records in Crab.MockCrm are synthetic development data. They contain no real customer, account, contact, or banking information.
    public async Task SeedAsync(
        MockCrmDbContext dbContext,
        TimeProvider timeProvider,
        CancellationToken cancellationToken = default)
    {
        if (await dbContext.Customers.AnyAsync(cancellationToken))
        {
            return;
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        DateOnly MaturityIn(int days) => today.AddDays(days);

        var customers = new[]
        {
            new Customer { Id = "CUS-001", FullName = "Nguyễn Văn An", Segment = "Priority", MaskedEmail = "a***@example.test", MaskedPhone = "09******12", AssignedRmId = "rm-demo-01" },
            new Customer { Id = "CUS-002", FullName = "Trần Thị Bình", Segment = "Affluent", MaskedEmail = "b***@example.test", MaskedPhone = "09******23", AssignedRmId = "rm-demo-01" },
            new Customer { Id = "CUS-003", FullName = "Lê Minh Anh", Segment = "Mass", MaskedEmail = "m***@example.test", MaskedPhone = "09******34", AssignedRmId = "rm-demo-01" },
            new Customer { Id = "CUS-004", FullName = "Phạm Quốc Huy", Segment = "Priority", MaskedEmail = "h***@example.test", MaskedPhone = "09******45", AssignedRmId = "rm-demo-01" },
            new Customer { Id = "CUS-005", FullName = "Võ Thanh Hà", Segment = "Affluent", MaskedEmail = "h***@example.test", MaskedPhone = "09******56", AssignedRmId = "rm-demo-01" },
            new Customer { Id = "CUS-006", FullName = "Đỗ Ngọc Lan", Segment = "Mass", MaskedEmail = "l***@example.test", MaskedPhone = "09******67", AssignedRmId = "rm-demo-02" },
            new Customer { Id = "CUS-007", FullName = "Bùi Gia Bảo", Segment = "Priority", MaskedEmail = "b***@example.test", MaskedPhone = "09******78", AssignedRmId = "rm-demo-02" },
            new Customer { Id = "CUS-008", FullName = "Hoàng Thu Trang", Segment = "Affluent", MaskedEmail = "t***@example.test", MaskedPhone = "09******89", AssignedRmId = "rm-demo-01" },
            new Customer { Id = "CUS-009", FullName = "Huỳnh Đức Long", Segment = "SME", MaskedEmail = "Not available", MaskedPhone = "Not available", AssignedRmId = "rm-demo-02" },
            new Customer { Id = "CUS-010", FullName = "Phan Mai Chi", Segment = "Mass", MaskedEmail = "c***@example.test", MaskedPhone = "09******90", AssignedRmId = "rm-demo-02" },
            new Customer { Id = "CUS-011", FullName = "Nguyễn Minh An", Segment = "Priority", MaskedEmail = "a***@example.test", MaskedPhone = "09******01", AssignedRmId = "rm-demo-01" },
            new Customer { Id = "CUS-012", FullName = "Trần Quốc Việt", Segment = "SME", MaskedEmail = "v***@example.test", MaskedPhone = "09******13", AssignedRmId = "rm-demo-02" },
            new Customer { Id = "CUS-013", FullName = "Lê Thảo My", Segment = "Affluent", MaskedEmail = "m***@example.test", MaskedPhone = "09******24", AssignedRmId = "rm-demo-02" },
            new Customer { Id = "CUS-014", FullName = "Phạm Thanh Tâm", Segment = "Mass", MaskedEmail = "t***@example.test", MaskedPhone = "09******35", AssignedRmId = "rm-demo-02" },
            new Customer { Id = "CUS-015", FullName = "Vũ Hải Yến", Segment = "Priority", MaskedEmail = "y***@example.test", MaskedPhone = "09******46", AssignedRmId = "rm-demo-01" }
        };

        var holdings = new[]
        {
            new ProductHolding { Id = "HOLD-001", CustomerId = "CUS-001", ProductCode = "TD-001", ProductName = "Term deposit 01", ProductType = "TermDeposit", StartDate = today.AddMonths(-6), MaturityDate = MaturityIn(7), Status = "Active" },
            new ProductHolding { Id = "HOLD-002", CustomerId = "CUS-001", ProductCode = "SAV-001", ProductName = "Everyday savings", ProductType = "Savings", StartDate = today.AddYears(-2), Status = "Active" },
            new ProductHolding { Id = "HOLD-003", CustomerId = "CUS-002", ProductCode = "TD-002", ProductName = "Term deposit 02", ProductType = "TermDeposit", StartDate = today.AddMonths(-3), MaturityDate = MaturityIn(14), Status = "Active" },
            new ProductHolding { Id = "HOLD-004", CustomerId = "CUS-002", ProductCode = "CC-001", ProductName = "Everyday credit card", ProductType = "CreditCard", StartDate = today.AddYears(-1), Status = "Active" },
            new ProductHolding { Id = "HOLD-005", CustomerId = "CUS-003", ProductCode = "TD-003", ProductName = "Term deposit 03", ProductType = "TermDeposit", StartDate = today.AddMonths(-2), MaturityDate = MaturityIn(30), Status = "Active" },
            new ProductHolding { Id = "HOLD-006", CustomerId = "CUS-003", ProductCode = "INS-001", ProductName = "Family protection", ProductType = "Insurance", StartDate = today.AddMonths(-8), Status = "Active" },
            new ProductHolding { Id = "HOLD-007", CustomerId = "CUS-004", ProductCode = "TD-004", ProductName = "Priority term deposit", ProductType = "TermDeposit", StartDate = today.AddMonths(-1), MaturityDate = MaturityIn(120), Status = "Active" },
            new ProductHolding { Id = "HOLD-008", CustomerId = "CUS-005", ProductCode = "TD-005", ProductName = "Matured term deposit", ProductType = "TermDeposit", StartDate = today.AddYears(-1), MaturityDate = MaturityIn(-10), Status = "Matured" },
            new ProductHolding { Id = "HOLD-009", CustomerId = "CUS-007", ProductCode = "TD-006", ProductName = "Growth term deposit", ProductType = "TermDeposit", StartDate = today.AddMonths(-5), MaturityDate = MaturityIn(7), Status = "Active" },
            new ProductHolding { Id = "HOLD-010", CustomerId = "CUS-007", ProductCode = "LOAN-001", ProductName = "Home loan", ProductType = "Loan", StartDate = today.AddYears(-3), MaturityDate = MaturityIn(90), Status = "Active" },
            new ProductHolding { Id = "HOLD-011", CustomerId = "CUS-008", ProductCode = "TD-007", ProductName = "Inactive term deposit", ProductType = "TermDeposit", StartDate = today.AddMonths(-4), MaturityDate = MaturityIn(5), Status = "Inactive" },
            new ProductHolding { Id = "HOLD-012", CustomerId = "CUS-008", ProductCode = "CC-002", ProductName = "Closed credit card", ProductType = "CreditCard", StartDate = today.AddYears(-2), Status = "Closed" },
            new ProductHolding { Id = "HOLD-013", CustomerId = "CUS-009", ProductCode = "SAV-002", ProductName = "Business savings", ProductType = "Savings", StartDate = today.AddMonths(-9), Status = "Active" },
            new ProductHolding { Id = "HOLD-014", CustomerId = "CUS-010", ProductCode = "LOAN-002", ProductName = "Matured personal loan", ProductType = "Loan", StartDate = today.AddYears(-2), MaturityDate = MaturityIn(-5), Status = "Matured" },
            new ProductHolding { Id = "HOLD-015", CustomerId = "CUS-010", ProductCode = "CC-003", ProductName = "Closed credit card", ProductType = "CreditCard", StartDate = today.AddYears(-1), MaturityDate = MaturityIn(14), Status = "Closed" },
            new ProductHolding { Id = "HOLD-016", CustomerId = "CUS-011", ProductCode = "TD-008", ProductName = "Relationship term deposit", ProductType = "TermDeposit", StartDate = today.AddMonths(-2), MaturityDate = MaturityIn(14), Status = "Active" },
            new ProductHolding { Id = "HOLD-017", CustomerId = "CUS-012", ProductCode = "INS-002", ProductName = "Business protection", ProductType = "Insurance", StartDate = today.AddMonths(-6), MaturityDate = MaturityIn(45), Status = "Active" },
            new ProductHolding { Id = "HOLD-018", CustomerId = "CUS-013", ProductCode = "TD-009", ProductName = "Long-term term deposit", ProductType = "TermDeposit", StartDate = today.AddMonths(-1), MaturityDate = MaturityIn(365), Status = "Active" },
            new ProductHolding { Id = "HOLD-019", CustomerId = "CUS-014", ProductCode = "SAV-003", ProductName = "Basic savings", ProductType = "Savings", StartDate = today.AddYears(-1), Status = "Closed" },
            new ProductHolding { Id = "HOLD-020", CustomerId = "CUS-015", ProductCode = "TD-010", ProductName = "New term deposit", ProductType = "TermDeposit", StartDate = today.AddMonths(-1), MaturityDate = MaturityIn(2), Status = "Active" },
            new ProductHolding { Id = "HOLD-021", CustomerId = "CUS-015", ProductCode = "LOAN-003", ProductName = "Education loan", ProductType = "Loan", StartDate = today.AddYears(-1), MaturityDate = MaturityIn(40), Status = "Active" },
            new ProductHolding { Id = "HOLD-022", CustomerId = "CUS-015", ProductCode = "INS-003", ProductName = "Future protection", ProductType = "Insurance", StartDate = today.AddMonths(-3), MaturityDate = MaturityIn(180), Status = "Active" },
            new ProductHolding { Id = "HOLD-023", CustomerId = "CUS-012", ProductCode = "TD-011", ProductName = "Maturity today deposit", ProductType = "TermDeposit", StartDate = today.AddMonths(-6), MaturityDate = MaturityIn(0), Status = "Active" }
        };

        await dbContext.Customers.AddRangeAsync(customers, cancellationToken);
        await dbContext.ProductHoldings.AddRangeAsync(holdings, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
