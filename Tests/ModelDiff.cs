using BookUs.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=NeverConnect;Trusted_Connection=True").Options);
var snapshot=db.GetService<IMigrationsAssembly>().ModelSnapshot!.Model;
snapshot=db.GetService<IModelRuntimeInitializer>().Initialize(snapshot,true);
var model=db.GetService<IDesignTimeModel>().Model;
var differences=db.GetService<IMigrationsModelDiffer>().GetDifferences(snapshot.GetRelationalModel(),model.GetRelationalModel());
foreach(var op in differences)
{
    Console.WriteLine(op.GetType().Name);
    if(op is AlterColumnOperation c)Console.WriteLine($"{c.Table}.{c.Name}: old {c.OldColumn.ColumnType}({c.OldColumn.MaxLength}) -> {c.ColumnType}({c.MaxLength})");
}
if(differences.Count!=0)Environment.ExitCode=1;
