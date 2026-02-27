using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using Microsoft.AspNetCore.SignalR;

using ArtsakhApp.Application.FileMetadataEntries;

namespace ArtsakhApp.Application.Conversations;

public partial class ConversationService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IHubContext<HubService> hubContext,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IFileMetadataService fileMetadataService) : IConversationService;
