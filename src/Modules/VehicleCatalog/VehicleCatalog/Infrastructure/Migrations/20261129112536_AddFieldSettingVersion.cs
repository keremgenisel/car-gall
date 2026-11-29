using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarGallery.Modules.VehicleCatalog.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFieldSettingVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "version",
                schema: "vehicle_catalog",
                table: "vehicle_field_settings",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            // `0030` D7 / AC-65 — var olan satırlar değerini bu varsayılandan alır. EF `HasData`
            // için üç `UpdateData` üretmişti; aynı değeri yazdıkları için silindi: kalsalardı
            // AC-65 varsayılanın işe yaradığını ölçemezdi. Model anlık görüntüsü `Version = 1`
            // taşıdığı için sonraki migration onları yeniden üretmez.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "version",
                schema: "vehicle_catalog",
                table: "vehicle_field_settings");
        }
    }
}
