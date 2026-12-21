using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class ThamSoConfiguration
    : IEntityTypeConfiguration<ThamSo>
{
    public void Configure(EntityTypeBuilder<ThamSo> builder)
    {
        builder.ToTable("THAMSO", table =>
        {
            table.HasCheckConstraint(
                "CK_THAMSO_MaThamSo",
                "[MaThamSo] = 1");

            table.HasCheckConstraint(
                "CK_THAMSO_TiLeTraTruoc",
                "[TiLeTraTruoc] >= 0 AND [TiLeTraTruoc] <= 1");
        });

        builder.HasKey(x => x.MaThamSo);

        builder.Property(x => x.MaThamSo)
            .HasColumnType("tinyint")
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(x => x.TiLeTraTruoc)
            .HasColumnType("decimal(5,4)")
            .HasDefaultValue(0.5000m)
            .ValueGeneratedNever()
            .IsRequired();
    }
}