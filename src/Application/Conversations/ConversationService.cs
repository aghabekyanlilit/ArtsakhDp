using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using Microsoft.AspNetCore.SignalR;

namespace ArtsakhApp.Application.Conversations;

public partial class ConversationService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IHubContext<HubService> hubContext,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IActionHistoryService actionHistoryService) : IConversationService;
