using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace JobTrack.Models;

public enum Stage { Applied, Screening, Interview, Offer, Accepted, Rejected, Withdrawn, Todo }

public class Application : IValidatableObject
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Company { get; set; } = "";

    [Required, StringLength(120), Display(Name = "Job title")]
    public string Role { get; set; } = "";

    [Display(Name = "Date applied"), DataType(DataType.Date)]
    public DateOnly AppliedOn { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Pop-up reminder")]
    public DateTime? ReminderAt { get; set; }

    [EnumDataType(typeof(Stage))]
    public Stage Status { get; set; }

    [Range(0, 60000), Display(Name = "Allocated time (minutes)")]
    public int Allocated { get; set; }

    [Range(0, 60000), Display(Name = "Manual time (minutes)")]
    public int Spent { get; set; }

    [StringLength(2000), Display(Name = "Job posting URL")]
    public string? Link { get; set; }

    [StringLength(4000)]
    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AppliedOn > DateOnly.FromDateTime(DateTime.Today) || AppliedOn == default)
            yield return new("Enter a valid application date up to today.", [nameof(AppliedOn)]);
        if (Link != null && (!Uri.TryCreate(Link, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https") || uri.Host.Length == 0))
            yield return new("Enter a full HTTP or HTTPS address.", [nameof(Link)]);
    }

    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public List<FocusSession> Sessions { get; } = [];

    public long TotalSeconds(long now) => Spent * 60L + Sessions.Sum(s => s.Elapsed(now)) / 1000;

    public static string FormatSeconds(long seconds) =>
        seconds % 60 == 0 ? Duration(seconds / 60) :
        seconds < 60 ? $"{seconds}s" : $"{Duration(seconds / 60)} {seconds % 60}s";

    public static string Duration(long minutes) =>
        minutes < 60 ? $"{minutes}m" : $"{minutes / 60}h {minutes % 60:00}m";
}

public class TrackerContext(DbContextOptions<TrackerContext> options) : DbContext(options)
{
    public DbSet<Goals> Goals => Set<Goals>();
    public DbSet<FocusSession> Sessions => Set<FocusSession>();
    public DbSet<Application> Applications => Set<Application>();
}
