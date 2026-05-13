using OrderTracking.Domain.Enums;
using OrderTracking.Domain.Exceptions;

namespace OrderTracking.Domain.Entities;

public sealed class TaskItem
{
    private TaskItem()
    {
    }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public bool IsCompleted { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public Priority Priority { get; private set; }
    public uint Version { get; private set; }

    public static TaskItem Create(string title, Priority priority, DateTimeOffset createdAt)
    {
        var normalizedTitle = NormalizeTitle(title);

        return new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = normalizedTitle,
            Priority = priority,
            CreatedAt = createdAt,
            IsCompleted = false,
            CompletedAt = null
        };
    }

    public void Complete(DateTimeOffset completedAt)
    {
        if (IsCompleted)
        {
            throw new DomainException("Task is already completed.");
        }

        IsCompleted = true;
        CompletedAt = completedAt;
    }

    private static string NormalizeTitle(string? title)
    {
        var normalizedTitle = title?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(normalizedTitle))
        {
            throw new DomainException("Title is required.");
        }

        if (normalizedTitle.Length > 200)
        {
            throw new DomainException("Title must not exceed 200 characters.");
        }

        return normalizedTitle;
    }
}
