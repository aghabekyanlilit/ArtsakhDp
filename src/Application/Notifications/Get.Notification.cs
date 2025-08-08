using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.Notifications.Models.Requests;
using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService
{
    private readonly string[] _notificationWriterRoles = [Roles.Admin, Roles.SuperAdmin];
    private bool IsInWriterRole => _notificationWriterRoles.Any(currentUserService.IsInRole);

    public async Task<PaginatedList<PersonForNotificationResponse>> GetPeoplePaginatedAsync(
        GetNotificationPeopleRequest request, CancellationToken cancellationToken)
    {
        var langCode = request.Language.ToCode();
        var notification = await GetEntityByIdAsync(request.NotificationId, cancellationToken);

        var usersQueryable = context.UserNotifications
            .Where(u => u.NotificationId == notification.Id)
            .Include(u => u.User)
            .ThenInclude(up => up.Person)
            .ThenInclude(p => p.PersonTranslations)
            //
            .Include(u => u.User)
            .ThenInclude(up => up.Person)
            .ThenInclude(p => p.RegistrationAddress)
            //
            .Include(u => u.User)
            .ThenInclude(up => up.Person)
            .ThenInclude(p => p.ResidentialAddress)
            //
            .Include(u => u.User)
            .ThenInclude(up => up.Person)
            .ThenInclude(p => p.Birthplace)
            .ThenInclude(b=>b.Republic)
            .Select(u => u.User);

        var projectedQuery = usersQueryable
            .Select(u => new
            {
                u.PersonId,
                u.UserName,
                u.Email,
                u.Person.SocialCard,
                u.Person.Birthdate,
                u.RegistrationStatus,
                u.Person.VerificationStatus,
                PersonTranslations = u.Person.PersonTranslations.ToList(),
                RegistrationAddress = new
                {
                    RepublicName = u.Person.RegistrationAddress!.Republic != null
                        ? u.Person.RegistrationAddress.Republic.RepublicContents
                            .Where(rc => rc.Language == request.Language)
                            .Select(rc => rc.Name)
                            .FirstOrDefault()
                        : null,
                    ProvinceName = u.Person.RegistrationAddress.Province != null
                        ? u.Person.RegistrationAddress.Province.ProvinceContents
                            .Where(pc => pc.Language == request.Language)
                            .Select(pc => pc.Name)
                            .FirstOrDefault()
                        : null,
                    CommunityName = u.Person.RegistrationAddress.Community != null
                        ? u.Person.RegistrationAddress.Community.CommunityContents
                            .Where(cc => cc.Language == request.Language)
                            .Select(cc => cc.Name)
                            .FirstOrDefault()
                        : null,
                    StreetAndNumber =
                        u.Person.RegistrationAddress != null ? u.Person.RegistrationAddress.StreetAndNumber : null
                },
                ResidentialAddress = new
                {
                    RepublicName = u.Person.ResidentialAddress!.Republic != null
                        ? u.Person.ResidentialAddress.Republic.RepublicContents
                            .Where(rc => rc.Language == request.Language)
                            .Select(rc => rc.Name)
                            .FirstOrDefault()
                        : null,
                    ProvinceName = u.Person.ResidentialAddress.Province != null
                        ? u.Person.ResidentialAddress.Province.ProvinceContents
                            .Where(pc => pc.Language == request.Language)
                            .Select(pc => pc.Name)
                            .FirstOrDefault()
                        : null,
                    CommunityName = u.Person.ResidentialAddress.Community != null
                        ? u.Person.ResidentialAddress.Community.CommunityContents
                            .Where(cc => cc.Language == request.Language)
                            .Select(cc => cc.Name)
                            .FirstOrDefault()
                        : null,
                    StreetAndNumber =
                        u.Person.ResidentialAddress != null ? u.Person.ResidentialAddress.StreetAndNumber : null
                },
                Birthplace = new
                {
                    RepublicName = u.Person.Birthplace!.Republic != null
                        ? u.Person.Birthplace.Republic.RepublicContents
                            .Where(rc => rc.Language == request.Language)
                            .Select(rc => rc.Name)
                            .FirstOrDefault()
                        : null,
                    ProvinceName = u.Person.Birthplace.Province != null
                        ? u.Person.Birthplace.Province.ProvinceContents
                            .Where(pc => pc.Language == request.Language)
                            .Select(pc => pc.Name)
                            .FirstOrDefault()
                        : null,
                    CommunityName = u.Person.Birthplace.Community != null
                        ? u.Person.Birthplace.Community.CommunityContents
                            .Where(cc => cc.Language == request.Language)
                            .Select(cc => cc.Name)
                            .FirstOrDefault()
                        : null,
                    StreetAndNumber = u.Person.Birthplace != null ? u.Person.Birthplace.StreetAndNumber : null
                },
                u.CreatedAt
            });

        var users = await projectedQuery
            .OrderByDescending(u => u.CreatedAt)
            .PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);

        var customers = users.Items.Select(user =>
        {
            var firstName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.Firstname);
            var lastName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.Lastname);
            var middleName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.Middlename);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            UserProgressStatus status = user.RegistrationStatus == RegistrationStatus.InitialProfileCompleted
                ? UserProgressStatus.InitialProfileCompleted
                : UserProgressStatusMapper.VerificationMap
                    .FirstOrDefault(kv => kv.Value == user.VerificationStatus)
                    .Key;

            return new PersonForNotificationResponse
            {
                PersonId = user.PersonId ?? Guid.Empty,
                FullName = fullName,
                PhoneNumber = user.UserName,
                Email = user.Email,
                SocialCard = user.SocialCard,
                Birthdate = user.Birthdate,
                RegistrationAddressResponse =
                    new AddressResponse
                    {
                        RepublicName = user.RegistrationAddress.RepublicName ?? "",
                        ProvinceName = user.RegistrationAddress.ProvinceName ?? "",
                        CommunityName = user.RegistrationAddress.CommunityName ?? "",
                        StreetAndNumber = user.RegistrationAddress.StreetAndNumber
                    },
                ResidentialAddressResponse = new AddressResponse
                {
                    RepublicName = user.ResidentialAddress.RepublicName ?? "",
                    ProvinceName = user.ResidentialAddress.ProvinceName ?? "",
                    CommunityName = user.ResidentialAddress.CommunityName ?? "",
                    StreetAndNumber = user.ResidentialAddress.StreetAndNumber
                },
                BirthplaceResponse = new AddressResponse
                {
                    RepublicName = user.Birthplace.RepublicName ?? "",
                    ProvinceName = user.Birthplace.ProvinceName ?? "",
                    CommunityName = user.Birthplace.CommunityName ?? "",
                    StreetAndNumber = user.Birthplace.StreetAndNumber
                },
                Status = status,
            };
        }).ToList();

        return new PaginatedList<PersonForNotificationResponse>(
            customers,
            users.TotalCount,
            request.PageNumber,
            request.PageSize
        );
    }

    public async Task<NotificationResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken)
    {
        var notification = await GetEntityByIdAsync(id, cancellationToken);
        var filter = notification.NotificationUserFilter;

        if (filter == null)
        {
            return new NotificationResponse(
                notification.Id,
                notification.Title,
                notification.Body,
                notification.CreatedBy,
                notification.Created,
                notification.SendingTypes.ToNotificationSendingTypeEnum(),
                null
            );
        }

        var republicIds = new HashSet<Guid>(
            new[] { filter.RegistrationAddressRepublicId, filter.ResidentialAddressRepublicId, filter.BirthplaceRepublicId }
            .Where(id => id.HasValue)
            .Select(id => id!.Value));

        var provinceIds = new HashSet<Guid>(
            new[] { filter.RegistrationAddressProvinceId, filter.ResidentialAddressProvinceId, filter.BirthplaceProvinceId }
            .Where(id => id.HasValue)
            .Select(id => id!.Value));

        var communityIds = new HashSet<Guid>(
            new[] { filter.RegistrationAddressCommunityId, filter.ResidentialAddressCommunityId, filter.BirthplaceCommunityId }
            .Where(id => id.HasValue)
            .Select(id => id!.Value));

        var republicsDict = await context.RepublicContents
            .Where(rc => republicIds.Contains(rc.RepublicId) && rc.Language == language)
            .ToDictionaryAsync(rc => rc.RepublicId, rc => rc.Name, cancellationToken);

        var provincesDict = await context.ProvinceContents
            .Where(pc => provinceIds.Contains(pc.ProvinceId) && pc.Language == language)
            .ToDictionaryAsync(pc => pc.ProvinceId, pc => pc.Name, cancellationToken);

        var communitiesDict = await context.CommunityContents
            .Where(cc => communityIds.Contains(cc.CommunityId) && cc.Language == language)
            .ToDictionaryAsync(cc => cc.CommunityId, cc => cc.Name, cancellationToken);

        AddressMiniResponse CreateAddressResponse(Guid? republicId, Guid? provinceId, Guid? communityId)
        {
            republicsDict.TryGetValue(republicId ?? Guid.Empty, out var republicName);
            provincesDict.TryGetValue(provinceId ?? Guid.Empty, out var provinceName);
            communitiesDict.TryGetValue(communityId ?? Guid.Empty, out var communityName);

            return new AddressMiniResponse
            {
                RepublicId = republicId,
                RepublicName = republicName,
                ProvinceId = provinceId,
                ProvinceName = provinceName,
                CommunityId = communityId,
                CommunityName = communityName
            };
        }

        var userFilterResponse = new NotificationUserFilterResponse
        {
            Id = filter.Id,
            BirthdateStart = filter.BirthdateStart,
            BirthdateEnd = filter.BirthdateEnd,
            Gender = filter.Gender,
            Status = filter.Status,

            RegistrationAddress = CreateAddressResponse(
                filter.RegistrationAddressRepublicId,
                filter.RegistrationAddressProvinceId,
                filter.RegistrationAddressCommunityId),

            ResidentialAddress = CreateAddressResponse(
                filter.ResidentialAddressRepublicId,
                filter.ResidentialAddressProvinceId,
                filter.ResidentialAddressCommunityId),

            BirthplaceAddress = CreateAddressResponse(
                filter.BirthplaceRepublicId,
                filter.BirthplaceProvinceId,
                filter.BirthplaceCommunityId)
        };

        return new NotificationResponse(
            notification.Id,
            notification.Title,
            notification.Body,
            notification.CreatedBy,
            notification.Created,
            notification.SendingTypes.ToNotificationSendingTypeEnum(),
            userFilterResponse
        );
    }

    public async Task<PaginatedList<NotificationResponse>> GetPaginatedAsync(GetPaginatedNotificationRequest request,
        CancellationToken cancellationToken)
    {
        var notificationsQuery = context.Notifications.AsNoTracking();

        notificationsQuery = FilterOwnershipByRoles(notificationsQuery);
        notificationsQuery = FilterNotificationsByQuery(notificationsQuery, request);

        return await notificationsQuery
            .Select(t => new NotificationResponse(
                t.Id,
                t.Title,
                t.Body,
                t.CreatedBy,
                t.Created,
                t.SendingTypes.ToNotificationSendingTypeEnum(),
                null))
            .PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);
    }

    private async Task<Notification> GetEntityByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await context.Notifications
            .Include(n => n.NotificationUserFilter)
            .FirstOrDefaultAsync(n =>
                n.Id == id &&
                (IsInWriterRole || n.UserNotifications.Any(un => un.UserId == currentUserService.Id)), cancellationToken);

        if (notification == null)
        {
            throw new NotFoundException(nameof(Notification), id);
        }

        return notification;
    }

    private IQueryable<Notification> FilterOwnershipByRoles(
        IQueryable<Notification> notificationsQuery)
    {
        if (!IsInWriterRole)
        {
            return notificationsQuery
                .Where(n => n.UserNotifications.Any(un => un.UserId == currentUserService.Id));
        }

        return notificationsQuery;
    }

    private IQueryable<Notification> FilterNotificationsByQuery(IQueryable<Notification> notificationsQuery,
        GetPaginatedNotificationRequest request)
    {
        if (DateTime.TryParse(request.CreatedStart, out var startDate))
            notificationsQuery = notificationsQuery.Where(n => n.Created >= startDate.Date);

        if (DateTime.TryParse(request.CreatedEnd, out var endDate))
            notificationsQuery = notificationsQuery.Where(n => n.Created <= endDate.Date);

        if (request.SendingTypes.Count != 0)
        {
            var sendingTypes = request.SendingTypes.Select(s => s.ToString());
            notificationsQuery = notificationsQuery
                .Where(n => n.SendingTypes.Any(type => sendingTypes.Contains(type)));
        }

        if (!string.IsNullOrWhiteSpace(request.Title))
        {
            var searchTerm = request.Title.ToLower();
            notificationsQuery = notificationsQuery.Where(x => x.Title.ToLower().Contains(searchTerm));
        }

        return notificationsQuery;
    }
}
