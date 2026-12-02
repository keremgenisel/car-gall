using CarGallery.BuildingBlocks.Text;
using CarGallery.BuildingBlocks;
using CarGallery.BuildingBlocks.Concurrency;
using CarGallery.Modules.Content.Domain;
using CarGallery.Modules.Content.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CarGallery.Modules.Content.Application;

/// <summary>Bir dilin sayfa metni girdisi; <c>null</c> ve boşluk = boş (D32).</summary>
internal sealed record PageTextInput(string Locale, string? Title, string? Body, string? Slug);

/// <summary>Bir dilin SSS girdisi metni.</summary>
internal sealed record FaqTextInput(string Locale, string? Question, string? Answer);

/// <summary>
/// `0017` — `Content`'in yazma yolu (C1). Her yazma bir sürüm taşır; okunan sürüm güncel
/// değilse ya da aynı sürümden paralel bir kayıt önce yazdıysa `concurrency.lost` (R10,
/// C14 — `409`). Dolu her alan her kayıtta doğrulanır, taslak boş alan taşıyabilir (D30);
/// yayındaki dilde zorunlu alan boşaltılamaz (D31).
/// </summary>
internal sealed class ContentCommands(ContentDbContext context, ContentLocaleOptions locales, IClock clock)
{
    /// <summary>Serbest sayfa oluşturur; bütün dilleri taslaktır (R1, AC-2).</summary>
    internal async Task<Result<(Guid Id, int Version)>> CreatePageAsync(
        IReadOnlyList<PageTextInput> texts,
        CancellationToken cancellationToken)
    {
        ContentPage page = ContentPage.CreateFree(clock.UtcNow);

        // X4 — yeni sayfada hiçbir dil yayında değil: zorunluluk yok; bellek içi kurallar, sonra slug tekilliği (bugünkü sıra).
        (FieldErrors errors, List<(string Locale, string Slug)> slugs) = ValidatePageTexts(texts);

        if (!errors.Any)
        {
            errors = await SlugErrorsAsync(page.Id, slugs, cancellationToken);
        }

        if (errors.Any)
        {
            return Result.Failure<(Guid, int)>(errors.ToError());
        }

        Apply(page, texts);
        context.Pages.Add(page);

        Result kayit = await SaveAsync(texts.Select(item => $"{item.Locale}.slug"), cancellationToken);

        return kayit.IsSuccess ? Result.Success((page.Id, page.Version)) : Result.Failure<(Guid, int)>(kayit.Error);
    }

    /// <summary>Sayfanın verilen dillerdeki metnini yazar; yayındaki dilde hemen yayına girer (R7).</summary>
    internal async Task<Result<int>> SavePageAsync(
        Guid id,
        int version,
        IReadOnlyList<PageTextInput> texts,
        CancellationToken cancellationToken)
    {
        // `0036` D1/D3 — aşama 2 (bellek içi, hedef okunmadan); hata varsa yanıt yalnız bu listedir.
        (FieldErrors errors, List<(string Locale, string Slug)> slugs) = ValidatePageTexts(texts);

        if (errors.Any)
        {
            return Result.Failure<int>(errors.ToError());
        }

        // Aşama 3 — varlık, sürüm.
        ContentPage? page = await LoadPageAsync(id, cancellationToken);

        if (page is null)
        {
            return Result.Failure<int>(new Error(ContentErrors.PageNotFound));
        }

        if (page.Version != version)
        {
            return Result.Failure<int>(new Error(ConcurrencyErrors.Lost));
        }

        // Aşama 4 — yayındaki dilde zorunlu alan (D2, P08), slug tekilliği yalnız zorunluluk temizse (R4 alt adımı).
        errors = RequiredWhenPublished(page, texts);

        if (!errors.Any)
        {
            errors = await SlugErrorsAsync(page.Id, slugs, cancellationToken);
        }

        if (errors.Any)
        {
            return Result.Failure<int>(errors.ToError());
        }

        IReadOnlyDictionary<string, (string Title, string Body)>? once = PrivacyNoticeVersioning.Capture(page);
        Apply(page, texts);
        page.Touch();
        PrivacyNoticeVersioning.Record(context, page, once, clock.UtcNow);

        Result kayit = await SaveAsync(texts.Select(item => $"{item.Locale}.slug"), cancellationToken);

        return kayit.IsSuccess ? Result.Success(page.Version) : Result.Failure<int>(kayit.Error);
    }

    /// <summary>R6 — dili yayına alır; başlık, gövde ve slug'ın üçü de dolu olmalı.</summary>
    internal async Task<Result<int>> PublishPageAsync(Guid id, int version, string locale, CancellationToken cancellationToken)
    {
        // `0036` D2 — dilin etkinliği gövdedir (yapılandırma): hedef okunmadan; sonra varlık ve sürüm.
        if (LocaleError(locale) is { } dilHatasi)
        {
            return Result.Failure<int>(dilHatasi);
        }

        ContentPage? page = await LoadPageAsync(id, cancellationToken);
        Error? hata = Precheck(page is null ? null : page.Version, version, ContentErrors.PageNotFound);

        if (hata is not null)
        {
            return Result.Failure<int>(hata);
        }

        PageLocalization? satir = page!.Localization(locale);
        FieldErrors errors = new();

        if (satir is null || satir.Title.Length == 0)
        {
            errors.Add($"{locale}.title", ContentErrors.FieldRequired);
        }

        if (satir is null || satir.Body.Length == 0)
        {
            errors.Add($"{locale}.body", ContentErrors.FieldRequired);
        }

        if (satir is null || satir.Slug.Length == 0)
        {
            errors.Add($"{locale}.slug", ContentErrors.FieldRequired);
        }

        if (errors.Any)
        {
            return Result.Failure<int>(errors.ToError());
        }

        IReadOnlyDictionary<string, (string Title, string Body)>? once = PrivacyNoticeVersioning.Capture(page);
        page.Publish(locale);
        page.Touch();
        PrivacyNoticeVersioning.Record(context, page, once, clock.UtcNow);

        Result kayit = await SaveAsync([], cancellationToken);

        return kayit.IsSuccess ? Result.Success(page.Version) : Result.Failure<int>(kayit.Error);
    }

    /// <summary>R8 — dili taslağa döndürür; metin korunur. Sistem sayfasında da yapılabilir (AC-23).</summary>
    internal async Task<Result<int>> UnpublishPageAsync(Guid id, int version, string locale, CancellationToken cancellationToken)
    {
        // `0036` D2 — dilin etkinliği gövdedir (yapılandırma): hedef okunmadan; sonra varlık ve sürüm.
        if (LocaleError(locale) is { } dilHatasi)
        {
            return Result.Failure<int>(dilHatasi);
        }

        ContentPage? page = await LoadPageAsync(id, cancellationToken);
        Error? hata = Precheck(page is null ? null : page.Version, version, ContentErrors.PageNotFound);

        if (hata is not null)
        {
            return Result.Failure<int>(hata);
        }

        IReadOnlyDictionary<string, (string Title, string Body)>? once = PrivacyNoticeVersioning.Capture(page!);
        page!.Unpublish(locale);
        page.Touch();
        PrivacyNoticeVersioning.Record(context, page, once, clock.UtcNow);

        Result kayit = await SaveAsync([], cancellationToken);

        return kayit.IsSuccess ? Result.Success(page.Version) : Result.Failure<int>(kayit.Error);
    }

    /// <summary>R8 — kalıcı silme; yalnız serbest sayfa. Eski slug'lar da gider (D13).</summary>
    internal async Task<Result> DeletePageAsync(Guid id, int version, CancellationToken cancellationToken)
    {
        ContentPage? page = await LoadPageAsync(id, cancellationToken);

        if (page is null)
        {
            return Result.Failure(new Error(ContentErrors.PageNotFound));
        }

        if (page.Version != version)
        {
            return Result.Failure(new Error(ConcurrencyErrors.Lost));
        }

        // `0036` D10 eki (U13) — sistem sayfası kuralı hedefe bağlıdır: sürümden sonra.
        if (page.IsSystem)
        {
            return Result.Failure(new Error(ContentErrors.SystemPageNotDeletable));
        }

        context.Pages.Remove(page);

        return await SaveAsync([], cancellationToken);
    }

    /// <summary>SSS girdisi oluşturur; sıranın sonuna eklenir (D36).</summary>
    internal async Task<Result<(Guid Id, int Version)>> CreateFaqEntryAsync(
        IReadOnlyList<FaqTextInput> texts,
        CancellationToken cancellationToken)
    {
        // `0036` D10 eki (U14) — doğrulama sıra konumu okunmadan önce; yeni girdide dil yayında değil, zorunluluk yok.
        FieldErrors errors = ValidateFaqTexts(texts);

        if (errors.Any)
        {
            return Result.Failure<(Guid, int)>(errors.ToError());
        }

        FaqEntry entry = FaqEntry.Create(await NextPositionAsync(cancellationToken));

        Apply(entry, texts);
        context.FaqEntries.Add(entry);

        Result kayit = await SaveAsync([], cancellationToken);

        return kayit.IsSuccess ? Result.Success((entry.Id, entry.Version)) : Result.Failure<(Guid, int)>(kayit.Error);
    }

    /// <summary>SSS girdisinin metnini yazar (R10'un kuralı SSS için de geçerli).</summary>
    internal async Task<Result<int>> SaveFaqEntryAsync(
        Guid id,
        int version,
        IReadOnlyList<FaqTextInput> texts,
        CancellationToken cancellationToken)
    {
        // `0036` D1/D3 — aşama 2 hedef okunmadan; aşama 4 (yayındaki dilde zorunlu alan) sürümden sonra.
        FieldErrors errors = ValidateFaqTexts(texts);

        if (errors.Any)
        {
            return Result.Failure<int>(errors.ToError());
        }

        FaqEntry? entry = await LoadFaqAsync(id, cancellationToken);

        if (entry is null)
        {
            return Result.Failure<int>(new Error(ContentErrors.FaqEntryNotFound));
        }

        if (entry.Version != version)
        {
            return Result.Failure<int>(new Error(ConcurrencyErrors.Lost));
        }

        errors = RequiredWhenPublished(entry, texts);

        if (errors.Any)
        {
            return Result.Failure<int>(errors.ToError());
        }

        Apply(entry, texts);
        entry.Touch();

        Result kayit = await SaveAsync([], cancellationToken);

        return kayit.IsSuccess ? Result.Success(entry.Version) : Result.Failure<int>(kayit.Error);
    }

    /// <summary>D29 — SSS girdisini yayına alır; soru ve cevabın ikisi de dolu olmalı.</summary>
    internal async Task<Result<int>> PublishFaqEntryAsync(Guid id, int version, string locale, CancellationToken cancellationToken)
    {
        // `0036` D2 — dilin etkinliği gövdedir (yapılandırma): hedef okunmadan; sonra varlık ve sürüm.
        if (LocaleError(locale) is { } dilHatasi)
        {
            return Result.Failure<int>(dilHatasi);
        }

        FaqEntry? entry = await LoadFaqAsync(id, cancellationToken);
        Error? hata = Precheck(entry is null ? null : entry.Version, version, ContentErrors.FaqEntryNotFound);

        if (hata is not null)
        {
            return Result.Failure<int>(hata);
        }

        FaqLocalization? satir = entry!.Localization(locale);
        FieldErrors errors = new();

        if (satir is null || satir.Question.Length == 0)
        {
            errors.Add($"{locale}.question", ContentErrors.FieldRequired);
        }

        if (satir is null || satir.Answer.Length == 0)
        {
            errors.Add($"{locale}.answer", ContentErrors.FieldRequired);
        }

        if (errors.Any)
        {
            return Result.Failure<int>(errors.ToError());
        }

        entry.Publish(locale);
        entry.Touch();

        Result kayit = await SaveAsync([], cancellationToken);

        return kayit.IsSuccess ? Result.Success(entry.Version) : Result.Failure<int>(kayit.Error);
    }

    /// <summary>SSS girdisinin dilini taslağa döndürür.</summary>
    internal async Task<Result<int>> UnpublishFaqEntryAsync(Guid id, int version, string locale, CancellationToken cancellationToken)
    {
        // `0036` D2 — dilin etkinliği gövdedir (yapılandırma): hedef okunmadan; sonra varlık ve sürüm.
        if (LocaleError(locale) is { } dilHatasi)
        {
            return Result.Failure<int>(dilHatasi);
        }

        FaqEntry? entry = await LoadFaqAsync(id, cancellationToken);
        Error? hata = Precheck(entry is null ? null : entry.Version, version, ContentErrors.FaqEntryNotFound);

        if (hata is not null)
        {
            return Result.Failure<int>(hata);
        }

        entry!.Unpublish(locale);
        entry.Touch();

        Result kayit = await SaveAsync([], cancellationToken);

        return kayit.IsSuccess ? Result.Success(entry.Version) : Result.Failure<int>(kayit.Error);
    }

    /// <summary>R8 — SSS girdisini kalıcı siler.</summary>
    internal async Task<Result> DeleteFaqEntryAsync(Guid id, int version, CancellationToken cancellationToken)
    {
        FaqEntry? entry = await LoadFaqAsync(id, cancellationToken);

        if (entry is null)
        {
            return Result.Failure(new Error(ContentErrors.FaqEntryNotFound));
        }

        if (entry.Version != version)
        {
            return Result.Failure(new Error(ConcurrencyErrors.Lost));
        }

        context.FaqEntries.Remove(entry);

        return await SaveAsync([], cancellationToken);
    }

    /// <summary>
    /// R18/D36 — girdiyi bir yukarı ya da aşağı taşır: komşusuyla yer değiştirir. Uçtaki
    /// girdi o yönde taşınmaz ve sıra dönmez; istek başarılıdır ama sıra değişmez (AC-78).
    /// Sıra metnin sürümünü değiştirmez: sıralamak, açık bir düzenleme formunu bayatlatmaz.
    /// </summary>
    internal async Task<Result> MoveFaqEntryAsync(Guid id, bool up, CancellationToken cancellationToken)
    {
        List<FaqEntry> sira = await context.FaqEntries
            .OrderBy(entry => entry.Position)
            .ThenBy(entry => entry.Id)
            .ToListAsync(cancellationToken);

        int index = sira.FindIndex(entry => entry.Id == id);

        if (index < 0)
        {
            return Result.Failure(new Error(ContentErrors.FaqEntryNotFound));
        }

        int komsu = up ? index - 1 : index + 1;

        if (komsu < 0 || komsu >= sira.Count)
        {
            return Result.Success();
        }

        // Konumlar önce 0..n-1'e normalleştirilir: silmenin bıraktığı boşluk ya da eşit
        // konum, yer değiştirmeyi etkisiz kılmasın.
        for (int i = 0; i < sira.Count; i++)
        {
            sira[i].Position = i;
        }

        (sira[index].Position, sira[komsu].Position) = (sira[komsu].Position, sira[index].Position);

        return await SaveAsync([], cancellationToken);
    }

    private static Error? Precheck(int? currentVersion, int version, string notFoundCode)
    {
        if (currentVersion is null)
        {
            return new Error(notFoundCode);
        }

        return currentVersion != version ? new Error(ConcurrencyErrors.Lost) : null;
    }

    /// <summary>`0036` D2 — yayınla/geri çek'te dil etkin mi (bellek içi; hedef okunmadan çağrılır).</summary>
    private Error? LocaleError(string locale)
    {
        if (locales.IsEnabled(locale))
        {
            return null;
        }

        FieldErrors errors = new();
        // `0037` D3 (K5) — tanınmayan dil yanıta yansımaz: temel ad.
        errors.Add("locale", ContentErrors.LocaleNotEnabled);
        return errors.ToError();
    }

    /// <summary>
    /// `0036` **D3** — sayfa metinlerinin bellek içi kuralları (dil, metin, uzunluk, bağlantı, slug biçimi); hedef almaz.
    /// Tekillik denetimine gidecek slug adaylarını da döner. Dil hatası öbür dillerin alan hatalarını bastırmaz (R4).
    /// </summary>
    private (FieldErrors Errors, List<(string Locale, string Slug)> Slugs) ValidatePageTexts(IReadOnlyList<PageTextInput> texts)
    {
        FieldErrors errors = new();

        // `0029` B7 (QA 2 BULGU-3) — veritabanına giden tekillik denetimi bütün bellek içi denetimlerden SONRA
        // ve yalnız hiçbiri hata vermediyse koşar: yanıt ya bellek içi hataları ya da tekillik hatasını taşır.
        List<(string Locale, string Slug)> tekillik = [];

        foreach (PageTextInput input in texts)
        {
            if (!locales.IsEnabled(input.Locale))
            {
                // `0037` D3 (K6, K7) — tanınmayan dil yanıta yansımaz: temel ad.
                errors.Add("locales", ContentErrors.LocaleNotEnabled);
                continue;
            }

            string onek = input.Locale;

            // `0029` D5 · D6 — metin kuralı önce ve alanın tek hatası; başlık tek satırlı, gövde çok satırlı.
            // Slug biçimli alandır: kendi ayrıştırıcısı denetim karakterini zaten reddediyor (P3).
            string? titleInvalid = ContentRules.TextError(input.Title, TextKind.SingleLine);
            string? bodyInvalid = ContentRules.TextError(input.Body, TextKind.MultiLine);
            string title = ContentRules.Normalize(input.Title, TextKind.SingleLine);
            string body = ContentRules.Normalize(input.Body, TextKind.MultiLine);
            string slug = ContentRules.Normalize(input.Slug, TextKind.SingleLine);

            if (titleInvalid is not null)
            {
                errors.Add($"{onek}.title", titleInvalid);
            }
            else if (ContentRules.Length(title) > ContentRules.TitleMax)
            {
                errors.Add($"{onek}.title", ContentErrors.TitleTooLong);
            }

            if (bodyInvalid is not null)
            {
                errors.Add($"{onek}.body", bodyInvalid);
            }
            else if (ContentRules.Length(body) > ContentRules.BodyMax)
            {
                errors.Add($"{onek}.body", ContentErrors.BodyTooLong);
            }
            else if (ContentRules.LinkError(body) is string bodyError)
            {
                errors.Add($"{onek}.body", bodyError);
            }

            // P3 — slug biçimli alan: yasak karakterli değerde bugünkü ayrıştırıcının kodu (`slug_invalid`)
            // korunur; ayrıştırıcı kabul ederse metin kuralının kodu. Veritabanı denetimi kuraldan sonra.
            if (ContentRules.TextError(input.Slug, TextKind.SingleLine) is string slugInvalid)
            {
                errors.Add($"{onek}.slug", ContentRules.SlugError(input.Slug!) ?? slugInvalid);
            }
            else if (slug.Length > 0)
            {
                if (ContentRules.SlugError(slug) is string slugError)
                {
                    errors.Add($"{onek}.slug", slugError);
                }
                else
                {
                    tekillik.Add((onek, slug));
                }
            }
        }

        return (errors, tekillik);
    }

    /// <summary>
    /// `0036` **D2/D3** — hedefe bağlı: yayındaki dilde zorunlu alan boşaltılamaz, dil sessizce taslağa düşmez (D31).
    /// Yalnız <see cref="ValidatePageTexts"/> boşken ve sürüm doğruyken çağrılır; bu yüzden alanın metin kuralı hatası
    /// burada olamaz (bugünkü "kural hatası varsa zorunluluk eklenmez" koşulu kendiliğinden sağlanır).
    /// </summary>
    private FieldErrors RequiredWhenPublished(ContentPage page, IReadOnlyList<PageTextInput> texts)
    {
        FieldErrors errors = new();

        foreach (PageTextInput input in texts.Where(item => locales.IsEnabled(item.Locale) && page.IsPublished(item.Locale)))
        {
            string onek = input.Locale;

            if (ContentRules.Normalize(input.Title, TextKind.SingleLine).Length == 0)
            {
                errors.Add($"{onek}.title", ContentErrors.FieldRequired);
            }

            if (ContentRules.Normalize(input.Body, TextKind.MultiLine).Length == 0)
            {
                errors.Add($"{onek}.body", ContentErrors.FieldRequired);
            }

            if (ContentRules.Normalize(input.Slug, TextKind.SingleLine).Length == 0)
            {
                errors.Add($"{onek}.slug", ContentErrors.FieldRequired);
            }
        }

        return errors;
    }

    /// <summary>Slug tekilliği (veritabanı); en son ve yalnız önceki listeler boşken.</summary>
    private async Task<FieldErrors> SlugErrorsAsync(Guid pageId, List<(string Locale, string Slug)> slugs, CancellationToken cancellationToken)
    {
        FieldErrors errors = new();

        foreach ((string onek, string slug) in slugs)
        {
            if (await SlugTakenAsync(pageId, onek, slug, cancellationToken))
            {
                errors.Add($"{onek}.slug", ContentErrors.SlugTaken);
            }
        }

        return errors;
    }

    /// <summary>`0036` **D3** — SSS metinlerinin bellek içi kuralları; hedef almaz (U7, U14).</summary>
    private FieldErrors ValidateFaqTexts(IReadOnlyList<FaqTextInput> texts)
    {
        FieldErrors errors = new();

        foreach (FaqTextInput input in texts)
        {
            if (!locales.IsEnabled(input.Locale))
            {
                // `0037` D3 (K6, K7) — tanınmayan dil yanıta yansımaz: temel ad.
                errors.Add("locales", ContentErrors.LocaleNotEnabled);
                continue;
            }

            string onek = input.Locale;

            // `0029` D5 · D6 — soru tek satırlı, cevap çok satırlı.
            string? questionInvalid = ContentRules.TextError(input.Question, TextKind.SingleLine);
            string? answerInvalid = ContentRules.TextError(input.Answer, TextKind.MultiLine);
            string question = ContentRules.Normalize(input.Question, TextKind.SingleLine);
            string answer = ContentRules.Normalize(input.Answer, TextKind.MultiLine);

            if (questionInvalid is not null)
            {
                errors.Add($"{onek}.question", questionInvalid);
            }
            else if (ContentRules.Length(question) > ContentRules.QuestionMax)
            {
                errors.Add($"{onek}.question", ContentErrors.QuestionTooLong);
            }

            if (answerInvalid is not null)
            {
                errors.Add($"{onek}.answer", answerInvalid);
            }
            else if (ContentRules.Length(answer) > ContentRules.AnswerMax)
            {
                errors.Add($"{onek}.answer", ContentErrors.AnswerTooLong);
            }
            else if (ContentRules.LinkError(answer) is string answerError)
            {
                errors.Add($"{onek}.answer", answerError);
            }
        }

        return errors;
    }

    /// <summary>`0036` **D2/D3** — hedefe bağlı: yayındaki dilde soru ve cevap boşaltılamaz (yalnız bellek içi liste boşken).</summary>
    private FieldErrors RequiredWhenPublished(FaqEntry entry, IReadOnlyList<FaqTextInput> texts)
    {
        FieldErrors errors = new();

        foreach (FaqTextInput input in texts.Where(item => locales.IsEnabled(item.Locale) && entry.Localization(item.Locale)?.Status == PublicationStatus.Published))
        {
            if (ContentRules.Normalize(input.Question, TextKind.SingleLine).Length == 0)
            {
                errors.Add($"{input.Locale}.question", ContentErrors.FieldRequired);
            }

            if (ContentRules.Normalize(input.Answer, TextKind.MultiLine).Length == 0)
            {
                errors.Add($"{input.Locale}.answer", ContentErrors.FieldRequired);
            }
        }

        return errors;
    }

    /// <summary>
    /// R13/R14/D30 — slug o dilde başka bir sayfanın (taslak dahil) güncel slug'ı ya da
    /// kaydedilmiş eski slug'ı mı. Sayfanın KENDİ eski slug'ı serbesttir (AC-55).
    /// </summary>
    private async Task<bool> SlugTakenAsync(Guid pageId, string locale, string slug, CancellationToken cancellationToken)
    {
        bool guncel = await context.Pages
            .Where(page => page.Id != pageId)
            .SelectMany(page => page.Localizations)
            .AnyAsync(satir => satir.Locale == locale && satir.Slug == slug, cancellationToken);

        if (guncel)
        {
            return true;
        }

        return await context.Pages
            .Where(page => page.Id != pageId)
            .SelectMany(page => page.OldSlugs)
            .AnyAsync(eski => eski.Locale == locale && eski.Slug == slug, cancellationToken);
    }

    private static void Apply(ContentPage page, IEnumerable<PageTextInput> texts)
    {
        foreach (PageTextInput input in texts)
        {
            page.SetTexts(
                input.Locale,
                ContentRules.Normalize(input.Title, TextKind.SingleLine),
                ContentRules.Normalize(input.Body, TextKind.MultiLine),
                ContentRules.Normalize(input.Slug, TextKind.SingleLine));
        }
    }

    private static void Apply(FaqEntry entry, IEnumerable<FaqTextInput> texts)
    {
        foreach (FaqTextInput input in texts)
        {
            entry.SetTexts(input.Locale, ContentRules.Normalize(input.Question, TextKind.SingleLine), ContentRules.Normalize(input.Answer, TextKind.MultiLine));
        }
    }

    private async Task<int> NextPositionAsync(CancellationToken cancellationToken) =>
        (await context.FaqEntries.MaxAsync(entry => (int?)entry.Position, cancellationToken) ?? -1) + 1;

    private Task<ContentPage?> LoadPageAsync(Guid id, CancellationToken cancellationToken) =>
        context.Pages.FirstOrDefaultAsync(page => page.Id == id, cancellationToken);

    private Task<FaqEntry?> LoadFaqAsync(Guid id, CancellationToken cancellationToken) =>
        context.FaqEntries.FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken);

    /// <summary>
    /// Kaydeder. Paralel kayıt kaybı (`DbUpdateConcurrencyException`) `409` olur (AC-32);
    /// iki sayfanın aynı anda aynı slug'ı alma yarışını veritabanının tekil indeksi yakalar
    /// ve o da slug alanının hatası olur.
    /// </summary>
    private async Task<Result> SaveAsync(IEnumerable<string> slugFields, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure(new Error(ConcurrencyErrors.Lost));
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            FieldErrors errors = new();

            foreach (string field in slugFields)
            {
                errors.Add(field, ContentErrors.SlugTaken);
            }

            return Result.Failure(errors.Any ? errors.ToError() : new Error(ConcurrencyErrors.Lost));
        }
    }
}
