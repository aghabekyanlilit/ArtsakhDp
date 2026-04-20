using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Helpers.Translation;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.Notifications.Models.Queries;
using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Services;

public class NotificationReader(
    IApplicationDbContext context) : INotificationReader
{
    //private readonly string[] _notificationWriterRoles = [Roles.Admin, Roles.SuperAdmin, Roles.Coordinator];
    //private bool IsInWriterRole => _notificationWriterRoles.Any(currentUserService.IsInRole);

    public async Task<PaginatedList<NotificationResponse>> GetPaginatedAsync(GetPaginatedNotificationQuery request,
        CancellationToken cancellationToken)
    {
        var notificationsQuery = context.Notifications.AsNoTracking()
            .Where(n => n.Category != NotificationCategory.Technical && n.NotificationUserFilterId != null);

        //notificationsQuery = FilterOwnershipByRoles(notificationsQuery);
        notificationsQuery = FilterNotificationsByQuery(notificationsQuery, request);

        return await notificationsQuery
            .OrderByDescending(t => t.Created)
            .Select(t => new NotificationResponse(
                t.Id,
                t.Title,
                t.Body,
                t.CreatedBy,
                t.Created,
                t.UserNotifications.Count(),
                t.SendingTypes.ToNotificationSendingTypeEnum(),
                null,
                t.Params))
            .PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);
    }
    //private IQueryable<Notification> FilterOwnershipByRoles(
    //   IQueryable<Notification> notificationsQuery)
    //{
    //    if (!IsInWriterRole)
    //    {
    //        return notificationsQuery
    //            .Where(n => n.UserNotifications.Any(un => un.UserId == currentUserService.Id));
    //    }

    //    return notificationsQuery;
    //}

    private IQueryable<Notification> FilterNotificationsByQuery(IQueryable<Notification> notificationsQuery,
        GetPaginatedNotificationQuery request)
    {
        if (DateTime.TryParse(request.CreatedStart, out var startDate))
            notificationsQuery = notificationsQuery.Where(n => n.Created.Date >= startDate.Date);

        if (DateTime.TryParse(request.CreatedEnd, out var endDate))
            notificationsQuery = notificationsQuery.Where(n => n.Created.Date <= endDate.Date);

        if (request.SendingTypes.Count != 0)
        {
            var sendingTypes = request.SendingTypes.Select(s => s.ToString());
            notificationsQuery = notificationsQuery
                .Where(n => n.SendingTypes.Any(type => sendingTypes.Contains(type)));
        }

        if (!string.IsNullOrWhiteSpace(request.Title))
        {
            var searchTerm = request.Title.Trim().ToLower();
            notificationsQuery = notificationsQuery.Where(x => x.Title.Trim().ToLower().Contains(searchTerm));
        }

        return notificationsQuery;
    }

    public async Task<PaginatedList<PersonForNotificationResponse>> GetPeoplePaginatedAsync(
        GetNotificationPeopleRequest request, CancellationToken cancellationToken)
    {
        var language = request.Language ?? Language.Hy;
        var langCode = language.ToCode();
        var notification = await GetEntityByIdAsync(request.NotificationId, cancellationToken);

        var usersQueryable = context.UserNotifications
            .Where(u => u.NotificationId == notification.Id)
            .Include(u => u.User.Person.PersonTranslations)
            //RegistrationAddress
            .Include(u => u.User.Person.RegistrationAddress.Republic.RepublicContents)
            .Include(u => u.User.Person.RegistrationAddress.Community.CommunityContents)
            .Include(u => u.User.Person.RegistrationAddress.Province.ProvinceContents)
            //ResidentialAddress
            .Include(u => u.User.Person.ResidentialAddress.Republic.RepublicContents)
            .Include(u => u.User.Person.ResidentialAddress.Community.CommunityContents)
            .Include(u => u.User.Person.ResidentialAddress.Province.ProvinceContents)
            //Birthplace
            .Include(u => u.User.Person.Birthplace.Republic.RepublicContents)
            .Include(u => u.User.Person.Birthplace.Community.CommunityContents)
            .Include(u => u.User.Person.Birthplace.Province.ProvinceContents);

        var projectedQuery = usersQueryable
            .Select(un => new
            {
                un.User.PersonId,
                UserName = un.UserPhoneNumber ?? un.User.UserName,
                Email = un.UserEmail ?? un.User.Email,
                un.User.Person.SocialCard,
                un.User.Person.Birthdate,
                un.User.Person.VerificationStatus,
                un.EmailState,
                un.SmsState,
                un.InAppState,
                PersonTranslations = un.User.Person.PersonTranslations.ToList(),
                RegistrationAddress = new
                {
                    RepublicName = un.User.Person.RegistrationAddress!.Republic != null
                        ? un.User.Person.RegistrationAddress.Republic.RepublicContents
                            .Where(rc => rc.Language == language)
                            .Select(rc => rc.Name)
                            .FirstOrDefault()
                        : null,
                    ProvinceName = un.User.Person.RegistrationAddress.Province != null
                        ? un.User.Person.RegistrationAddress.Province.ProvinceContents
                            .Where(pc => pc.Language == language)
                            .Select(pc => pc.Name)
                            .FirstOrDefault()
                        : null,
                    CommunityName = un.User.Person.RegistrationAddress.Community != null
                        ? un.User.Person.RegistrationAddress.Community.CommunityContents
                            .Where(cc => cc.Language == language)
                            .Select(cc => cc.Name)
                            .FirstOrDefault()
                        : null,
                    StreetAndNumber =
                        un.User.Person.RegistrationAddress != null ? un.User.Person.RegistrationAddress.StreetAndNumber : null
                },
                ResidentialAddress = new
                {
                    RepublicName = un.User.Person.ResidentialAddress!.Republic != null
                        ? un.User.Person.ResidentialAddress.Republic.RepublicContents
                            .Where(rc => rc.Language == language)
                            .Select(rc => rc.Name)
                            .FirstOrDefault()
                        : null,
                    ProvinceName = un.User.Person.ResidentialAddress.Province != null
                        ? un.User.Person.ResidentialAddress.Province.ProvinceContents
                            .Where(pc => pc.Language == language)
                            .Select(pc => pc.Name)
                            .FirstOrDefault()
                        : null,
                    CommunityName = un.User.Person.ResidentialAddress.Community != null
                        ? un.User.Person.ResidentialAddress.Community.CommunityContents
                            .Where(cc => cc.Language == language)
                            .Select(cc => cc.Name)
                            .FirstOrDefault()
                        : null,
                    StreetAndNumber =
                        un.User.Person.ResidentialAddress != null ? un.User.Person.ResidentialAddress.StreetAndNumber : null
                },
                Birthplace = new
                {
                    RepublicName = un.User.Person.Birthplace!.Republic != null
                        ? un.User.Person.Birthplace.Republic.RepublicContents
                            .Where(rc => rc.Language == language)
                            .Select(rc => rc.Name)
                            .FirstOrDefault()
                        : null,
                    ProvinceName = un.User.Person.Birthplace.Province != null
                        ? un.User.Person.Birthplace.Province.ProvinceContents
                            .Where(pc => pc.Language == language)
                            .Select(pc => pc.Name)
                            .FirstOrDefault()
                        : null,
                    CommunityName = un.User.Person.Birthplace.Community != null
                        ? un.User.Person.Birthplace.Community.CommunityContents
                            .Where(cc => cc.Language == language)
                            .Select(cc => cc.Name)
                            .FirstOrDefault()
                        : null,
                    StreetAndNumber = un.User.Person.Birthplace != null ? un.User.Person.Birthplace.StreetAndNumber : null
                },
                un.User.CreatedAt
            });

        var users = await projectedQuery
            .OrderByDescending(u => u.CreatedAt)
            .PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);

        var customers = users.Items.Select(user =>
        {
            var fullName = TranslationHelper.GetFullName(user.PersonTranslations, langCode, true);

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
                Status = user.VerificationStatus,
                EmailState = user.EmailState,
                SmsState = user.SmsState,
                InAppState = user.InAppState,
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
                null,
                notification.SendingTypes.ToNotificationSendingTypeEnum(),
                null,
                notification.Params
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
            null,
            notification.SendingTypes.ToNotificationSendingTypeEnum(),
            userFilterResponse,
            notification.Params
        );
    }

    private async Task<Notification> GetEntityByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await context.Notifications
            .Include(n => n.NotificationUserFilter)
            .FirstOrDefaultAsync(n =>
                    n.Id == id,
                cancellationToken);

        if (notification == null)
        {
            throw new NotFoundException(nameof(Notification), id);
        }

        return notification;
    }
}
