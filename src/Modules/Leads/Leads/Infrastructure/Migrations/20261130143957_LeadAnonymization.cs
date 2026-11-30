using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarGallery.Modules.Leads.Infrastructure.Migrations
{
    /// <summary>
    /// `0033` D3 — talepte kişisel bilgileri silme: iki kolon (kim/ne zaman), iki kısıt ve bir tetikleyici. Yalnız
    /// <c>leads</c> şeması (C8).
    ///
    /// <para><b>Tetikleyici</b> <c>trg_leads_contact_guard</c> (satır düzeyi, <c>BEFORE UPDATE</c>) "geri alınamaz"ı kod
    /// yoluna değil veritabanına dayandırır (`0018` D23 deseni): iletişim kolonu yalnız boşaltılabilir, kimse
    /// düzenleyemez ve geri dolduramaz; silinmiş satırın silme kaydı değişmez. EF dışı ham <c>UPDATE</c>'i de durdurur
    /// (AC-63). Diğer kolonlara dokunmaz.</para>
    ///
    /// <para><b>Ret metni yalnız kararlı kod taşır</b> (AC-74): <c>NEW</c>/<c>OLD</c>'un hiçbir değeri metne,
    /// <c>DETAIL</c>'e ya da <c>HINT</c>'e girmez. Kısıt ihlalinde PostgreSQL'in kendi "Failing row contains" ayrıntısı
    /// sunucu günlüğüne düşebilir; operatör notu <c>docs/deploy.md</c>'de (D11).</para>
    ///
    /// <para><b>Down</b> tetikleyiciyi, işlevini, iki kısıtı ve iki kolonu kaldırır; silinen iletişim bilgisi geri
    /// gelmez, yalnız "kim, ne zaman" kaybolur. Geri dönüş planı <c>docs/deploy.md</c> § 6 (D22).</para>
    /// </summary>
    public partial class LeadAnonymization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "anonymized_at",
                schema: "leads",
                table: "leads",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "anonymized_by_staff_id",
                schema: "leads",
                table: "leads",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_leads_anonymization_pair",
                schema: "leads",
                table: "leads",
                sql: "(anonymized_at IS NULL) = (anonymized_by_staff_id IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_leads_anonymized_contact_empty",
                schema: "leads",
                table: "leads",
                sql: "anonymized_at IS NULL OR (full_name IS NULL AND phone IS NULL AND email IS NULL AND message IS NULL)");

            migrationBuilder.Sql(
                """
                CREATE FUNCTION leads.guard_lead_contact() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    IF (NEW.full_name IS NOT NULL AND NEW.full_name IS DISTINCT FROM OLD.full_name)
                        OR (NEW.phone IS NOT NULL AND NEW.phone IS DISTINCT FROM OLD.phone)
                        OR (NEW.email IS NOT NULL AND NEW.email IS DISTINCT FROM OLD.email)
                        OR (NEW.message IS NOT NULL AND NEW.message IS DISTINCT FROM OLD.message) THEN
                        RAISE EXCEPTION 'leads.contact_immutable';
                    END IF;

                    IF OLD.anonymized_at IS NOT NULL
                        AND (NEW.anonymized_at IS DISTINCT FROM OLD.anonymized_at
                            OR NEW.anonymized_by_staff_id IS DISTINCT FROM OLD.anonymized_by_staff_id) THEN
                        RAISE EXCEPTION 'leads.anonymization_immutable';
                    END IF;

                    RETURN NEW;
                END;
                $$;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER trg_leads_contact_guard
                BEFORE UPDATE ON leads.leads
                FOR EACH ROW
                EXECUTE FUNCTION leads.guard_lead_contact();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_leads_contact_guard ON leads.leads;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS leads.guard_lead_contact();");

            migrationBuilder.DropCheckConstraint(
                name: "ck_leads_anonymization_pair",
                schema: "leads",
                table: "leads");

            migrationBuilder.DropCheckConstraint(
                name: "ck_leads_anonymized_contact_empty",
                schema: "leads",
                table: "leads");

            migrationBuilder.DropColumn(
                name: "anonymized_at",
                schema: "leads",
                table: "leads");

            migrationBuilder.DropColumn(
                name: "anonymized_by_staff_id",
                schema: "leads",
                table: "leads");
        }
    }
}
