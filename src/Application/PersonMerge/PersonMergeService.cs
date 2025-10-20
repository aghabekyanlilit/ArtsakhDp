using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.PersonMerge;
public partial class PersonMergeService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService) : IPersonMergeService;
