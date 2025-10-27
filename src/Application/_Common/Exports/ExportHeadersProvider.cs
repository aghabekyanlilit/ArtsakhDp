using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Exports;
public static class ExportHeadersProvider
{
    public static IReadOnlyList<string> GetHeaders(ExportType exportType, Language language)
    {
        return exportType switch
        {
            ExportType.FamilyHeads => GetFamilyHeadsHeaders(language),
            ExportType.People => GetPeopleHeaders(language),
            ExportType.Buildings => GetBuildingsHeaders(language),
            ExportType.Lands => GetLandsHeaders(language),
            ExportType.MovableProperties => GetMovablePropertiesHeaders(language),
            ExportType.LegalPeople => GetLegalPeopleHeaders(language),
            _ => throw new ArgumentOutOfRangeException(nameof(exportType), exportType, null)
        };
    }

    private static IReadOnlyList<string> GetFamilyHeadsHeaders(Language language)
    {
        return language switch
        {
            Language.Hy => new[]
            {
                    "#", "ԱԱՀ", "Հանրային ծառայության համարանիշ (ՀԾՀ)", "Փաստաթղթի համար", "Ծննդյան ամսաթիվ",
                    "Գրանցման հասցե", "Հեռախոսահամար", "Էլ. փոստ",
                    "Կարգավիճակ", "Ընտանիքի անդամների քանակ"
                },
            Language.Ru => new[]
            {
                    "#", "ФИО", "Номерной знак общественных услуг (НЗОУ)", "Номер документа", "Дата рождения", "Адрес регистрации",
                    "Номер телефона", "Электронная почта", "Статус",
                    "Количество членов семьи"
                },
            _ => new[]
            {
                    "#", "Full Name", "Social service number (SSN)", "Document Number", "Date of birth", "Registration address",
                    "Phone Number", "Email", "Status",
                    "Family members count"
            }
        };
    }

    private static IReadOnlyList<string> GetPeopleHeaders(Language language)
    {
        return language switch
        {
            Language.Hy => new[]
            {
                "#", "ԱԱՀ", "Հանրային ծառայության համարանիշ (ՀԾՀ)", "Անձնագիր | Ծննդյան վկայական", "Ծննդյան ամսաթիվ",
                "Գրանցման հասցե", "Էլ. փոստ", "Նախապես հաստատված", "Հաշիվ"
            },
            Language.Ru => new[]
            {
                "#", "ФИО", "Номерной знак общественных услуг (НЗОУ)", "Паспорт | Свидетельство о рождении", "Дата рождения",
                "Адрес регистрации", "Электронная почта", "Предварительно проверено", "Аккаунт"
            },
            _ => new[]
            {
                "#", "Full Name", "Social service number (SSN)", "Passport | Birth Certificate", "Date of birth",
                "Registration address", "Email", "Pre-verified", "Account"
            }
        };
    }

    private static IReadOnlyList<string> GetBuildingsHeaders(Language language)
    {
        return language switch
        {
            Language.Hy => new[]
            {
                "#", "Կոդ", "Շենքի տեսակ", "Սեփականության վկայականի համար", "Մակերես",
                "Գրանցման հասցե", "Սեփականատեր", "Համասեփականատերեր", "Կարգավիճակ"
            },
            Language.Ru => new[]
            {
                "#", "Код", "Тип строения", "Номер свидетельства о регистрации права собственности", "Площадь",
                "Адрес регистрации", "Владелец", "Совладельцы", "Статус"
            },
            _ => new[]
            {
                "#", "Code", "Building Type", "Ownership Registration Certificate Number", "Area",
                "Registration address", "Owner", "Co-owners", "Status"
            }
        };
    }

    public static IReadOnlyList<string> GetLandsHeaders(Language language)
    {
        return language switch
        {
            Language.Hy => new[]
            {
                "#", "Կոդ", "Հողամասի նպատակային նշանակություն", "Սեփականության վկայականի համար", "Մակերես",
                "Գրանցման հասցե", "Սեփականատեր", "Համասեփականատերեր", "Կարգավիճակ"
            },
            Language.Ru => new[]
            {
                "#", "Код", "Назначение земельного участка", "Номер свидетельства о регистрации права собственности", "Площадь",
                "Адрес регистрации", "Владелец", "Совладельцы", "Статус"
            },
            _ => new[]
            {
                "#", "Code", "Land Plot Designation", "Ownership Registration Certificate Number", "Area",
                "Registration address", "Owner", "Co-owners", "Status"
            }
        };
    }

    public static IReadOnlyList<string> GetMovablePropertiesHeaders(Language language)
    {
        return language switch
        {
            Language.Hy => new[]
            {
                "#", "Կոդ", "Շարժական գույքի տեսակ", "Գրանցման համար", "Բրենդ",
                "Թափքի տեսակ", "Թողարկման ամսաթիվ", "VIN կոդ", "Սեփականատեր", "Համասեփականատերեր", "Կարգավիճակ"
            },
            Language.Ru => new[]
            {
                "#", "Код", "Вид движимого имущества", "Регистрационный номер", "Марка",
                "Тип кузова", "Дата выпуска", "VIN-код", "Владелец", "Совладельцы", "Статус"
            },
            _ => new[]
            {
                "#", "Code", "Type of Movable Property", "Registration Number", "Brand",
                "Body Type", "Release Date", "VIN Code", "Owner", "Co-owners", "Status"
            }
        };
    }

    public static IReadOnlyList<string> GetLegalPeopleHeaders(Language language)
    {
        return language switch
        {
            Language.Hy => new[]
            {
                "#", "Կոդ", "Կազմակերպության անվանում", "Իրավաբանական ձևը", "Գրանցման համար",
                "ՀՎՀՀ", "Գրանցման ամսաթիվ", "Սեփականության բաժինը տոկոսներով", "Անցած տարվա շրջանառություն", "Ակտիվների արժեք", "Գրանցման հասցե",
                "Սեփականատեր", "Համասեփականատերեր", "Կարգավիճակ"
            },
            Language.Ru => new[]
            {
                "#", "Код", "Название", "Организационно-правовая форма", "Регистрационный номер",
                "ИНН", "Дата регистрации", "Доля владения в процентах", "Оборот за последний год работы",
                "Стоимость активов", "Адрес регистрации", "Владелец", "Совладельцы", "Статус"
            },
            _ => new[]
            {
                "#", "Code", "Name", "Legal Form", "Registration Number",
                "Tax Identification Number (TIN)", "Registration Date", "Ownership Percentage", "Turnover for the Last Year",
                "Assets Value", "Registration address", "Owner", "Co-owners", "Status"
            }
        };
    }
}
