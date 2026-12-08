using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PracticeManager.Staff.Infrastructure.Data.Configurations;

internal static class MappingExtensions
{
    public static PropertyBuilder<TProperty> Column<T, TProperty>(
        this EntityTypeBuilder<T> builder,
        Expression<Func<T, TProperty>> property,
        string column)
        where T : class
        => builder.Property(property).HasColumnName(column);

    public static PropertyBuilder<string?> Jsonb<T>(
        this EntityTypeBuilder<T> builder,
        Expression<Func<T, string?>> property,
        string column)
        where T : class
        => builder.Property(property).HasColumnName(column).HasColumnType("jsonb");
}
