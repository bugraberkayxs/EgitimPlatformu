// Dosya Yolu: Hubs/ChatHub.cs
using EgitimPlatformu.Data;
using EgitimPlatformu.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging; // ILogger için
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EgitimPlatformu.Hubs // Namespace'inizi kontrol edin
{
	[Authorize]
	public class ChatHub : Hub
	{
		private readonly AppDbContext _context;
		private readonly UserManager<User> _userManager;
		private readonly ILogger<ChatHub> _logger;
		private static readonly Dictionary<string, string> UserConnections = new Dictionary<string, string>();

		public ChatHub(AppDbContext context, UserManager<User> userManager, ILogger<ChatHub> logger)
		{
			_context = context;
			_userManager = userManager;
			_logger = logger;
		}

		public override async Task OnConnectedAsync()
		{
			var user = await GetCurrentUserAsync();
			if (user != null)
			{
				lock (UserConnections) { UserConnections[user.Id] = Context.ConnectionId; }
				_logger.LogInformation("User {UserId} connected with ConnectionId {ConnectionId}", user.Id, Context.ConnectionId);
				// İsteğe bağlı: Diğer kullanıcılara online durumu bildir
				// await Clients.Others.SendAsync("UserOnline", user.Id); 
			}
			await base.OnConnectedAsync();
		}

		public override async Task OnDisconnectedAsync(Exception? exception)
		{
			var user = await GetCurrentUserAsync();
			if (user != null)
			{
				lock (UserConnections)
				{
					if (UserConnections.ContainsKey(user.Id) && UserConnections[user.Id] == Context.ConnectionId)
					{
						UserConnections.Remove(user.Id);
					}
				}
				_logger.LogInformation("User {UserId} disconnected with ConnectionId {ConnectionId}. Exception: {ExceptionMessage}", user.Id, Context.ConnectionId, exception?.Message);
				// İsteğe bağlı: Diğer kullanıcılara offline durumu bildir
				// await Clients.Others.SendAsync("UserOffline", user.Id);
			}
			await base.OnDisconnectedAsync(exception);
		}

		public async Task SendMessage(string receiverUserId, string messageContent)
		{
			var sender = await GetCurrentUserAsync();
			if (sender == null || string.IsNullOrWhiteSpace(receiverUserId) || string.IsNullOrWhiteSpace(messageContent))
			{
				_logger.LogWarning("SendMessage validation failed. Sender: {SenderId}, Receiver: {ReceiverId}, ContentEmpty: {ContentEmpty}", sender?.Id, receiverUserId, string.IsNullOrWhiteSpace(messageContent));
				return;
			}

			var receiver = await _userManager.FindByIdAsync(receiverUserId);
			if (receiver == null)
			{
				_logger.LogWarning("SendMessage failed: Receiver user with ID {ReceiverUserId} not found.", receiverUserId);
				return;
			}

			var message = new Message
			{
				SenderId = sender.Id,
				ReceiverId = receiverUserId,
				Content = messageContent,
				Timestamp = DateTime.UtcNow, // UTC olarak kaydet
				IsRead = false
			};

			_context.Messages.Add(message);
			await _context.SaveChangesAsync();
			_logger.LogInformation("Message from {SenderId} to {ReceiverId} saved. ID: {MessageId}", sender.Id, receiverUserId, message.Id);

			string? receiverConnectionId = UserConnections.GetValueOrDefault(receiverUserId);

			var messageForClient = new
			{
				messageId = message.Id,
				senderId = sender.Id,
				senderName = $"{sender.FirstName} {sender.LastName}".Trim(),
				senderProfilePictureUrl = sender.ProfilePictureUrl ?? "/images/default_avatar.png",
				receiverId = receiverUserId,
				receiverName = $"{receiver.FirstName} {receiver.LastName}".Trim(),
				content = message.Content,
				timestamp = message.Timestamp.ToString("o"), // ISO 8601 UTC formatında gönder
				isSentByCurrentUser = false // Alıcı için
			};

			if (receiverConnectionId != null)
			{
				await Clients.Client(receiverConnectionId).SendAsync("ReceiveMessage", messageForClient);
			}

			// Gönderene de mesajın bir kopyasını gönder (isSentByCurrentUser = true ile)
			var messageForSender = new
			{ /* ... messageForClient ile aynı, sadece isSentByCurrentUser = true ... */
				messageId = message.Id,
				senderId = sender.Id,
				senderName = $"{sender.FirstName} {sender.LastName}".Trim(),
				senderProfilePictureUrl = sender.ProfilePictureUrl ?? "/images/default_avatar.png",
				receiverId = receiverUserId,
				receiverName = $"{receiver.FirstName} {receiver.LastName}".Trim(),
				content = message.Content,
				timestamp = message.Timestamp.ToString("o"),
				isSentByCurrentUser = true
			};
			await Clients.Caller.SendAsync("ReceiveMessage", messageForSender);
		}

		public async Task LoadMessageHistory(string contactUserId)
		{
			var currentUser = await GetCurrentUserAsync();
			if (currentUser == null || string.IsNullOrEmpty(contactUserId)) return;

			_logger.LogInformation("User {UserId} requested message history with {ContactUserId}.", currentUser.Id, contactUserId);

			var messagesFromDb = await _context.Messages
				.Where(m => (m.SenderId == currentUser.Id && m.ReceiverId == contactUserId) ||
							 (m.SenderId == contactUserId && m.ReceiverId == currentUser.Id))
				.Include(m => m.Sender) // Gönderen bilgilerini de alalım
				.OrderBy(m => m.Timestamp)
				.Take(100) // Son 100 mesajı al (isteğe bağlı)
				.ToListAsync();

			var messageViewModels = messagesFromDb.Select(m => {
				var timestampAsUtc = DateTime.SpecifyKind(m.Timestamp, DateTimeKind.Utc); // Veritabanından geleni UTC olarak işaretle
				return new
				{
					messageId = m.Id,
					senderId = m.SenderId,
					senderName = (m.Sender != null) ? $"{m.Sender.FirstName} {m.Sender.LastName}".Trim() : "Bilinmeyen",
					senderProfilePictureUrl = m.Sender?.ProfilePictureUrl ?? "/images/default_avatar.png",
					receiverId = m.ReceiverId, // Alıcı bilgisi de eklenebilir
					content = m.Content,
					timestamp = timestampAsUtc.ToString("o"), // ISO 8601 UTC formatında gönder
					isSentByCurrentUser = m.SenderId == currentUser.Id,
					isRead = m.IsRead
				};
			}).ToList();

			await Clients.Caller.SendAsync("ReceiveMessageHistory", messageViewModels);
			_logger.LogInformation("Sent {Count} history messages to user {UserId} for contact {ContactUserId}.", messageViewModels.Count, currentUser.Id, contactUserId);

			// Okunmamış mesajları okundu olarak işaretleme (ayrı bir client çağrısı ile yapılabilir)
		}

		public async Task UserTyping(string receiverUserId, bool isTyping)
		{
			var sender = await GetCurrentUserAsync();
			if (sender == null || string.IsNullOrEmpty(receiverUserId)) return;
			string? receiverConnectionId = UserConnections.GetValueOrDefault(receiverUserId);
			if (receiverConnectionId != null)
			{
				await Clients.Client(receiverConnectionId).SendAsync("SetTyping", sender.Id, isTyping);
			}
		}

		private async Task<User?> GetCurrentUserAsync()
		{
			var userId = Context.UserIdentifier;
			if (string.IsNullOrEmpty(userId)) return null;
			return await _userManager.FindByIdAsync(userId);
		}
	}
}