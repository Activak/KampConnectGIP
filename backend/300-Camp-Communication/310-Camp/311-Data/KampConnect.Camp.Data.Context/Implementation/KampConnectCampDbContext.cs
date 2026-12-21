using KampConnect.Camp.Data.Entity.Activities;
using KampConnect.Camp.Data.Entity.Camps;
using KampConnect.Camp.Data.Entity.Groups;
using KampConnect.Camp.Data.Entity.Invitations;
using KampConnect.Camp.Data.Entity.Messaging;
using KampConnect.Camp.Data.Entity.Participants;
using KampConnect.Camp.Data.Entity.Snapshots;
using KampConnect.Camp.Data.Entity.Staff;
using Microsoft.EntityFrameworkCore;

namespace KampConnect.Camp.Data.Context.Implementation;

public class KampConnectCampDbContext(
    DbContextOptions<KampConnectCampDbContext> options) : DbContext(options)
{
    public DbSet<Entity.Camps.Camp> Camps { get; set; }

    public DbSet<CampStatusHistory> CampStatusHistory { get; set; }

    public DbSet<Group> Groups { get; set; }

    public DbSet<Participant> Participants { get; set; }

    public DbSet<ParticipantGuardianScope> ParticipantGuardianScopes { get; set; }

    public DbSet<StaffAssignment> StaffAssignments { get; set; }

    public DbSet<Activity> Activities { get; set; }

    public DbSet<CampInviteCode> CampInviteCodes { get; set; }

    public DbSet<CampJoinRequest> CampJoinRequests { get; set; }

    public DbSet<UserSnapshot> UserSnapshots { get; set; }

    public DbSet<OutboxMessage> OutboxMessages { get; set; }

    public DbSet<ProcessedEvent> ProcessedEvents { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure the Camp entity
        modelBuilder.Entity<Entity.Camps.Camp>(entity =>
        {
            entity.HasKey(e => e.camp_id);
            entity.Property(e => e.tenant_id).IsRequired();
            entity.Property(e => e.name).IsRequired().HasMaxLength(150);
            entity.Property(e => e.location).HasMaxLength(200);
            entity.Property(e => e.start_date).IsRequired();
            entity.Property(e => e.end_date).IsRequired();
            entity.Property(e => e.status).IsRequired().HasConversion<string>().HasMaxLength(50);
            entity.Property(e => e.is_published).IsRequired();
            entity.Property(e => e.created_at).IsRequired();

            // Kampen van een organisatie snel opvragen
            entity.HasIndex(e => new { e.tenant_id, e.start_date });
        });

        // Configure the CampStatusHistory entity
        modelBuilder.Entity<CampStatusHistory>(entity =>
        {
            entity.HasKey(e => e.camp_status_history_id);
            entity.Property(e => e.camp_id).IsRequired();
            entity.Property(e => e.from_status).HasConversion<string>().HasMaxLength(50);
            entity.Property(e => e.to_status).IsRequired().HasConversion<string>().HasMaxLength(50);
            entity.Property(e => e.changed_at).IsRequired();

            // Kamp weg = geschiedenis weg
            entity.HasOne(e => e.Camp)
                  .WithMany(c => c.StatusHistory)
                  .HasForeignKey(e => e.camp_id)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure the Group entity
        modelBuilder.Entity<Group>(entity =>
        {
            entity.HasKey(e => e.group_id);
            entity.Property(e => e.camp_id).IsRequired();
            entity.Property(e => e.name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.created_at).IsRequired();

            // Kamp weg = groepen weg
            entity.HasOne(e => e.Camp)
                  .WithMany(c => c.Groups)
                  .HasForeignKey(e => e.camp_id)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure the Participant entity
        modelBuilder.Entity<Participant>(entity =>
        {
            entity.HasKey(e => e.participant_id);
            entity.Property(e => e.camp_id).IsRequired();
            entity.Property(e => e.child_user_id).IsRequired();
            entity.Property(e => e.joined_at).IsRequired();
            entity.Property(e => e.is_active).IsRequired();

            // Een kind kan maar één keer actief deelnemen aan hetzelfde kamp
            entity.HasIndex(e => new { e.camp_id, e.child_user_id })
                  .IsUnique()
                  .HasFilter("is_active");

            // Kamp weg = deelnemers weg
            entity.HasOne(e => e.Camp)
                  .WithMany(c => c.Participants)
                  .HasForeignKey(e => e.camp_id)
                  .OnDelete(DeleteBehavior.Cascade);

            // Groep weg = deelnemer blijft, enkel de verwijzing vervalt
            entity.HasOne(e => e.Group)
                  .WithMany(g => g.Participants)
                  .HasForeignKey(e => e.group_id)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure the ParticipantGuardianScope entity
        modelBuilder.Entity<ParticipantGuardianScope>(entity =>
        {
            entity.HasKey(e => e.participant_guardian_scope_id);
            entity.Property(e => e.participant_id).IsRequired();
            entity.Property(e => e.guardian_user_id).IsRequired();
            entity.Property(e => e.in_scope_since).IsRequired();
            entity.Property(e => e.is_active).IsRequired();

            // Snel "mijn kinderen" opzoeken voor een ouder
            entity.HasIndex(e => new { e.guardian_user_id, e.is_active });

            // Deelnemer weg = scope weg
            entity.HasOne(e => e.Participant)
                  .WithMany(p => p.GuardianScopes)
                  .HasForeignKey(e => e.participant_id)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure the StaffAssignment entity
        modelBuilder.Entity<StaffAssignment>(entity =>
        {
            entity.HasKey(e => e.staff_assignment_id);
            entity.Property(e => e.camp_id).IsRequired();
            entity.Property(e => e.staff_user_id).IsRequired();
            entity.Property(e => e.staff_role).IsRequired().HasConversion<string>().HasMaxLength(50);
            entity.Property(e => e.assigned_at).IsRequired();

            entity.HasIndex(e => new { e.camp_id, e.staff_user_id });

            // Kamp weg = toewijzingen weg
            entity.HasOne(e => e.Camp)
                  .WithMany(c => c.StaffAssignments)
                  .HasForeignKey(e => e.camp_id)
                  .OnDelete(DeleteBehavior.Cascade);

            // Groep weg = toewijzing blijft (geldt dan voor het hele kamp)
            entity.HasOne(e => e.Group)
                  .WithMany()
                  .HasForeignKey(e => e.group_id)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure the Activity entity
        modelBuilder.Entity<Activity>(entity =>
        {
            entity.HasKey(e => e.activity_id);
            entity.Property(e => e.camp_id).IsRequired();
            entity.Property(e => e.title).IsRequired().HasMaxLength(150);
            entity.Property(e => e.starts_at).IsRequired();
            entity.Property(e => e.created_at).IsRequired();

            // Programma van een kamp chronologisch opvragen
            entity.HasIndex(e => new { e.camp_id, e.starts_at });

            // Kamp weg = activiteiten weg
            entity.HasOne(e => e.Camp)
                  .WithMany(c => c.Activities)
                  .HasForeignKey(e => e.camp_id)
                  .OnDelete(DeleteBehavior.Cascade);

            // Groep weg = activiteit blijft (geldt dan voor het hele kamp)
            entity.HasOne(e => e.Group)
                  .WithMany()
                  .HasForeignKey(e => e.group_id)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure the CampInviteCode entity
        modelBuilder.Entity<CampInviteCode>(entity =>
        {
            entity.HasKey(e => e.invite_code_id);
            entity.Property(e => e.camp_id).IsRequired();
            entity.Property(e => e.purpose).IsRequired().HasConversion<string>().HasMaxLength(50);
            entity.Property(e => e.code).IsRequired().HasMaxLength(16);
            entity.Property(e => e.created_by_user_id).IsRequired();
            entity.Property(e => e.use_count).IsRequired();
            entity.Property(e => e.created_at).IsRequired();
            entity.Property(e => e.expires_at).IsRequired();

            // Inwisselen zoekt enkel op de code (altijd in hoofdletters bewaard)
            entity.HasIndex(e => e.code).IsUnique();

            // Codes van een kamp per doel opvragen (bv. de actieve oudercode)
            entity.HasIndex(e => new { e.camp_id, e.purpose });

            // Kamp weg = codes weg
            entity.HasOne(e => e.Camp)
                  .WithMany(c => c.InviteCodes)
                  .HasForeignKey(e => e.camp_id)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure the CampJoinRequest entity
        modelBuilder.Entity<CampJoinRequest>(entity =>
        {
            entity.HasKey(e => e.join_request_id);
            entity.Property(e => e.camp_id).IsRequired();
            entity.Property(e => e.invite_code_id).IsRequired();
            entity.Property(e => e.guardian_user_id).IsRequired();
            entity.Property(e => e.child_user_id).IsRequired();
            entity.Property(e => e.child_display_name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.status).IsRequired().HasConversion<string>().HasMaxLength(50);
            entity.Property(e => e.requested_at).IsRequired();

            // Per kind maar één openstaande aanvraag per kamp
            entity.HasIndex(e => new { e.camp_id, e.child_user_id })
                  .IsUnique()
                  .HasFilter("status = 'pending'");

            // Openstaande aanvragen van een kamp opvragen
            entity.HasIndex(e => new { e.camp_id, e.status });

            // Kamp weg = aanvragen weg
            entity.HasOne(e => e.Camp)
                  .WithMany(c => c.JoinRequests)
                  .HasForeignKey(e => e.camp_id)
                  .OnDelete(DeleteBehavior.Cascade);

            // Een code met aanvragen verwijder je niet (intrekken volstaat)
            entity.HasOne(e => e.InviteCode)
                  .WithMany()
                  .HasForeignKey(e => e.invite_code_id)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure the UserSnapshot entity (id komt van de User-service)
        modelBuilder.Entity<UserSnapshot>(entity =>
        {
            entity.HasKey(e => e.user_id);
            entity.Property(e => e.user_id).ValueGeneratedNever();
            entity.Property(e => e.display_name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.is_active).IsRequired();
            entity.Property(e => e.updated_at).IsRequired();
        });

        // Configure the OutboxMessage entity
        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(e => e.outbox_message_id);
            entity.Property(e => e.event_name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.payload).IsRequired().HasColumnType("jsonb");
            entity.Property(e => e.occurred_at).IsRequired();

            // Nog niet verstuurde berichten snel vinden
            entity.HasIndex(e => e.occurred_at).HasFilter("published_at IS NULL");
        });

        // Configure the ProcessedEvent entity (id komt van het binnenkomende event)
        modelBuilder.Entity<ProcessedEvent>(entity =>
        {
            entity.HasKey(e => e.event_id);
            entity.Property(e => e.event_id).ValueGeneratedNever();
            entity.Property(e => e.event_name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.processed_at).IsRequired();
        });
    }
}
