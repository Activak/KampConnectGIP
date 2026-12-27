using KampConnect.Messaging.Data.Entity.Conversations;
using KampConnect.Messaging.Data.Entity.Memberships;
using KampConnect.Messaging.Data.Entity.Messages;
using Microsoft.EntityFrameworkCore;
using KampConnect.Messaging.Data.Entity.Messaging;

namespace KampConnect.Messaging.Data.Context.Implementation;

/// <summary>Database van de Messaging-service: gesprekken, deelnemers en berichten.</summary>
public class KampConnectMessagingDbContext(
    DbContextOptions<KampConnectMessagingDbContext> options) : DbContext(options)
{
    public DbSet<Conversation> Conversations { get; set; }

    public DbSet<ConversationParticipant> ConversationParticipants { get; set; }

    public DbSet<Message> Messages { get; set; }

    public DbSet<ProcessedEvent> ProcessedEvents { get; set; }

    public DbSet<CampStaff> CampStaff { get; set; }

    public DbSet<CampParticipant> CampParticipants { get; set; }

    public DbSet<CampGuardian> CampGuardians { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure the Conversation entity
        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.HasKey(e => e.conversation_id);
            entity.Property(e => e.tenant_id).IsRequired();
            entity.Property(e => e.conversation_type).IsRequired().HasConversion<string>().HasMaxLength(50);
            entity.Property(e => e.conversation_audience).HasConversion<string>().HasMaxLength(50);
            entity.Property(e => e.title).HasMaxLength(150);
            entity.Property(e => e.created_at).IsRequired();

            // Gesprekken van een organisatie opvragen, eventueel per kamp
            entity.HasIndex(e => new { e.tenant_id, e.camp_id });
            entity.HasIndex(e => new {e.camp_id, e.group_id, e.conversation_audience})
                  .IsUnique()
                  .AreNullsDistinct(false)
                  .HasFilter("\"conversation_audience\" IS NOT NULL");
        });

        // Configure the ConversationParticipant entity
        modelBuilder.Entity<ConversationParticipant>(entity =>
        {
            entity.HasKey(e => e.conversation_participant_id);
            entity.Property(e => e.conversation_id).IsRequired();
            entity.Property(e => e.user_id).IsRequired();
            entity.Property(e => e.joined_at).IsRequired();
            entity.Property(e => e.is_muted).IsRequired();

            // Een gebruiker zit maar één keer in hetzelfde gesprek
            entity.HasIndex(e => new { e.conversation_id, e.user_id }).IsUnique();

            // Snel "mijn gesprekken" opzoeken
            entity.HasIndex(e => e.user_id);

            // Gesprek weg = deelnemers weg
            entity.HasOne(e => e.Conversation)
                  .WithMany(c => c.Participants)
                  .HasForeignKey(e => e.conversation_id)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure the Message entity
        modelBuilder.Entity<Message>(entity =>
        {
            entity.HasKey(e => e.message_id);
            entity.Property(e => e.conversation_id).IsRequired();
            entity.Property(e => e.sender_user_id).IsRequired();
            entity.Property(e => e.body).IsRequired().HasMaxLength(4000);
            entity.Property(e => e.sent_at).IsRequired();

            // Historiek van een gesprek chronologisch opvragen
            entity.HasIndex(e => new { e.conversation_id, e.sent_at });

            // Een gesprek met berichten verwijder je niet (berichten blijven altijd bewaard)
            entity.HasOne(e => e.Conversation)
                  .WithMany(c => c.Messages)
                  .HasForeignKey(e => e.conversation_id)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure the ProcessedEvent entity
        modelBuilder.Entity<ProcessedEvent>(entity =>
        {
            entity.HasKey(e => e.event_id);
            entity.Property(e => e.event_id).ValueGeneratedNever();
            entity.Property(e => e.event_name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.processed_at).IsRequired();
        });

        // Configure the CampStaff entity (de id's komen uit Camp, nooit zelf genereren)
        modelBuilder.Entity<CampStaff>(entity =>
        {
            entity.HasKey(e => e.staff_assignment_id);
            entity.Property(e => e.staff_assignment_id).ValueGeneratedNever();
            entity.HasIndex(e => e.camp_id);
            entity.HasIndex(e => e.staff_user_id);
        });

        // Configure the CampParticipant entity
        modelBuilder.Entity<CampParticipant>(entity =>
        {
            entity.HasKey(e => e.participant_id);
            entity.Property(e => e.participant_id).ValueGeneratedNever();
            entity.HasIndex(e => e.camp_id);
        });

        // Configure the CampGuardian entity
        modelBuilder.Entity<CampGuardian>(entity =>
        {
            entity.HasKey(e => new { e.participant_id, e.guardian_user_id });
            entity.HasIndex(e => e.camp_id);
            entity.HasIndex(e => e.guardian_user_id);
        });
    }
}
