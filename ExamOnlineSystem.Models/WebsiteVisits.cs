using System.ComponentModel.DataAnnotations;

namespace ExamOnlineSystem.Models;

public class WebsiteVisits
{
    [Key]
    public int Id { get; set; }
    public string IpAddress { get; set; }
    public string Url { get; set; }
    public string UserAgent { get; set; }
    public DateTime VisitedAt { get; set; }
}