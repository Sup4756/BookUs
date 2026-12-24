using BookUs.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BookUs.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261224230000_CustomerPurchasePermission")]
public sealed class CustomerPurchasePermission : Migration
{
    // Data only: preserve existing role permissions and grant the new default to Customer.
    protected override void Up(MigrationBuilder migrationBuilder)=>migrationBuilder.Sql("""
        INSERT INTO AspNetRoleClaims (RoleId, ClaimType, ClaimValue)
        SELECT r.Id, 'permission', 'Purchase.Create' FROM AspNetRoles r
        WHERE r.NormalizedName = 'CUSTOMER'
          AND NOT EXISTS (SELECT 1 FROM AspNetRoleClaims c
              WHERE c.RoleId = r.Id AND c.ClaimType = 'permission' AND c.ClaimValue = 'Purchase.Create');
        """);

    protected override void Down(MigrationBuilder migrationBuilder)=>migrationBuilder.Sql("""
        DELETE FROM AspNetRoleClaims WHERE ClaimType = 'permission' AND ClaimValue = 'Purchase.Create'
        AND RoleId IN (SELECT Id FROM AspNetRoles WHERE NormalizedName = 'CUSTOMER');
        """);
}
