using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.CoOwners;
public partial class CoOwnerService(
    IApplicationDbContext context,
    ICodeGenerator codeGenerator,
    ICurrentUserService currentUserService,
    IActionHistoryService actionHistoryService) : ICoOwnerService;
