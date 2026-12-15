using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using KnowledgeHub.Domain.Entities;

namespace KnowledgeHub.DataAccess.EntityConfigurations;

public class MessageConfigs : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Content).IsRequired();

        // The list of sources is saved in one JSON column instead of a separate table.
        builder.OwnsMany(m => m.Sources, sources => sources.ToJson());

        builder.HasIndex(m => new { m.ConversationId, m.CreatedAt });
    }
}
