using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using WaySprout.Domain.Entities;

namespace WaySprout.Infrastructure.Persistence;

public class JobApplicationEntityConfiguration : IEntityTypeConfiguration<JobApplication>
{
  public void Configure(EntityTypeBuilder<JobApplication> builder)
  {
    builder.HasKey(a => a.Id);

    builder.Property(a => a.Company).IsRequired();
    builder.Property(a => a.Position).IsRequired();
    builder.Property(a => a.Description).IsRequired();

    var notesComparer = new ValueComparer<IList<string>>(
      (left, right) => left!.SequenceEqual(right!),
      notes => notes.Aggregate(0, (hash, note) => HashCode.Combine(hash, note.GetHashCode())),
      notes => notes.ToList());

    builder.Property(a => a.Notes).HasConversion(
      notes => JsonSerializer.Serialize(notes),
      json => JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>(),
      notesComparer);
  }
}