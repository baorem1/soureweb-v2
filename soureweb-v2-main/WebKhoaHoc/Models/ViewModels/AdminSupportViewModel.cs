using System;
using System.Collections.Generic;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Models.ViewModels
{
    public class AdminSupportViewModel
    {
        public List<SupportConversationViewModel> Conversations { get; set; } = new();
        public SupportConversationViewModel? SelectedConversation { get; set; }
    }

    public class SupportConversationViewModel
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = "Khách vãng lai";
        public string? PhoneNumber { get; set; }
        public KenhChat Channel { get; set; }
        public TrangThaiHoiThoai Status { get; set; }
        public bool AIEnabled { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string LastMessage { get; set; } = string.Empty;
        public List<SupportMessageViewModel> Messages { get; set; } = new();
    }

    public class SupportMessageViewModel
    {
        public int Id { get; set; }
        public VaiTroTinNhan SenderRole { get; set; }
        public string Content { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public DateTime SentAt { get; set; }
        public bool SentSuccessfully { get; set; }
    }

    public class SupportMessageRequest
    {
        public int? ConversationId { get; set; }
        public string? Message { get; set; }
    }

    public class SupportImageMessageRequest
    {
        public int? ConversationId { get; set; }
        public string? Message { get; set; }
        public IFormFile? Image { get; set; }
    }
}
