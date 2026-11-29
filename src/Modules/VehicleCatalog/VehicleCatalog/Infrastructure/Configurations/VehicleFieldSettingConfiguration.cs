using CarGallery.Modules.VehicleCatalog.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarGallery.Modules.VehicleCatalog.Infrastructure.Configurations;

internal sealed class VehicleFieldSettingConfiguration : IEntityTypeConfiguration<VehicleFieldSetting>
{
    public void Configure(EntityTypeBuilder<VehicleFieldSetting> builder)
    {
        builder.ToTable("vehicle_field_settings");

        builder.HasKey(setting => setting.FieldKey);

        builder.Property(setting => setting.FieldKey).HasColumnName("field_key").HasMaxLength(60);

        // Durum adı veritabanında çevrilmiş hâliyle saklanmaz; kod saklanır (Yasak Listesi 22).
        builder.Property(setting => setting.FormState).HasColumnName("form_state").HasConversion<int>();
        builder.Property(setting => setting.PublicVisibility).HasColumnName("public_visibility").HasConversion<int>();
        builder.Property(setting => setting.IsCore).HasColumnName("is_core");

        // `0030` D7 — migration varsayılanı ve `HasData` aynı değeri söyler (CLARIFY B8).
        builder.Property(setting => setting.Version).HasColumnName("version").HasDefaultValue(1).IsConcurrencyToken();

        // Alan listesi kodda tanımlı, sabit ve versiyonludur; kullanıcı yeni alan tanımlayamaz
        // (F5, Yasak Listesi 40). Bu yüzden çekirdek alanlar migration ile gelir.
        builder.HasData(
            new VehicleFieldSetting
            {
                FieldKey = VehicleFieldKeys.BodyType,
                FormState = FieldFormState.Required,
                PublicVisibility = FieldPublicVisibility.Visible,
                IsCore = true,
                Version = 1,
            },
            // Tramer: açık ama Gizli bir opsiyonel alan (docs/architecture.md § 4). Galeri
            // bilgiyi kayıt altına alır, vitrinde göstermez. Liste yanıtında hiç bulunmaz
            // ve daraltma ekseni olarak da sunulmaz (F3, AC-24).
            new VehicleFieldSetting
            {
                FieldKey = VehicleFieldKeys.DamageRecordAmount,
                FormState = FieldFormState.Optional,
                PublicVisibility = FieldPublicVisibility.Hidden,
                IsCore = false,
                Version = 1,
            },
            // `0016a` R8 · D5 — parça haritası: Opsiyonel + Görünür. Galeri değeri girdiğinde
            // vitrin onu şema olarak gösterir (`0016b`); değer yoksa bölüm hiç basılmaz.
            new VehicleFieldSetting
            {
                FieldKey = VehicleFieldKeys.PaintChangeMap,
                FormState = FieldFormState.Optional,
                PublicVisibility = FieldPublicVisibility.Visible,
                IsCore = false,
                Version = 1,
            });
    }
}
