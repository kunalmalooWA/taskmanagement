using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Options;

public class EmailOptions
{
    [Required] public string Host { get; set; } = "";
    [Range(1, 65535)] public int Port { get; set; } = 587;
    [Required, EmailAddress] public string FromEmail { get; set; } = "";
    public string FromName { get; set; } = "Task Management";
    public string? Username { get; set; }   // empty = no auth (Papercut)
    public string? Password { get; set; }
}