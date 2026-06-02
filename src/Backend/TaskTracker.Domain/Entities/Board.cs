using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Domain.Entities;

[Table("Boards")]
public class Board
{
    [Key]
    public int Id { get; set; }

    public required string Title { get; set; }

    public string? Description { get; set; }

    public bool IsArchived { get; set; }

    public ArchivationStatus ArchivationStatus { get; set; } = ArchivationStatus.None;

    public bool IsReadOnly { get; set; }

    public required string BackgroundColor { get; set; }

    public BoardVisibility Visibility { get; set; } = BoardVisibility.Private;

    public DateTime CreatedAt { get; set; }
    public int CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }

    public User Creator { get; set; }

    public User? Modifier { get; set; }

    public List<BoardColumn> Columns { get; set; } = [];

    public List<User> Members { get; set; } = [];

    public List<BoardMember> BoardMembers { get; set; } = [];

    public List<Invitation> Invitations { get; set; } = [];
}

