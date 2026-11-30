using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaEventos.Infrastructure.Migrations
{
    public partial class CompletarDatosEvento : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>("BannerUrl", "Eventos", "nvarchar(500)", maxLength: 500, nullable: false, defaultValue: "");
            migrationBuilder.Sql("UPDATE [Eventos] SET [FechaEvento] = DATEADD(day, 1, GETDATE()) WHERE [FechaEvento] IS NULL;");
            migrationBuilder.Sql("UPDATE [Eventos] SET [FechaCreacion] = GETDATE() WHERE [FechaCreacion] IS NULL;");
            migrationBuilder.AlterColumn<DateTime>("FechaEvento", "Eventos", "datetime2", nullable: false, oldClrType: typeof(DateTime), oldType: "datetime2", oldNullable: true);
            migrationBuilder.AlterColumn<DateTime>("FechaCreacion", "Eventos", "datetime2", nullable: false, oldClrType: typeof(DateTime), oldType: "datetime2", oldNullable: true);
        }
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>("FechaEvento", "Eventos", "datetime2", nullable: true, oldClrType: typeof(DateTime), oldType: "datetime2");
            migrationBuilder.AlterColumn<DateTime>("FechaCreacion", "Eventos", "datetime2", nullable: true, oldClrType: typeof(DateTime), oldType: "datetime2");
            migrationBuilder.DropColumn("BannerUrl", "Eventos");
        }
    }
}
