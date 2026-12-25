using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;

namespace Velsoir.Tests;

public class PhotoTests : AppTest
{
    private const string OwnPhoto = "/uploads/menu/alpha.png";

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Saving_the_caterer_profile_keeps_package_photos(bool withNewLogo)
    {
        await GiveAlphaItsOwnPhotoAsync();
        var caterer = await App.SignInAsync("a@test.local");

        await PostFormAsync(caterer, "/Profile/EditCaterer", withNewLogo ? "ProfileImageFile" : null,
            ("FullName", "Alpha Kitchen"), ("BrandName", "Alpha Kitchen Renamed"));

        Assert.Equal("Alpha Kitchen Renamed", await App.DbAsync(db => db.CatererProfiles
            .Where(c => c.CatererProfileId == World.CatererA.CatererProfileId).Select(c => c.BrandName).SingleAsync()));
        Assert.Equal(OwnPhoto, await AlphaPhotoAsync());
    }

    [Fact]
    public async Task Editing_a_package_keeps_its_photo()
    {
        await GiveAlphaItsOwnPhotoAsync();
        var caterer = await App.SignInAsync("a@test.local");

        await EditAlphaAsync(caterer, photoField: null);

        Assert.Equal(OwnPhoto, await AlphaPhotoAsync());
    }

    [Fact]
    public async Task A_caterer_can_give_a_package_its_own_photo()
    {
        var caterer = await App.SignInAsync("a@test.local");

        await EditAlphaAsync(caterer, photoField: "ImageFile");

        string? photo = await AlphaPhotoAsync();
        Assert.StartsWith("/uploads/menu/", photo);
        Assert.True(File.Exists(Path.Combine(App.WebRoot, photo!.TrimStart('/'))));
    }

    private Task<HttpResponseMessage> EditAlphaAsync(HttpClient caterer, string? photoField) =>
        PostFormAsync(caterer, "/Caterer/EditMenu", photoField,
            ("MenuItemId", World.Alpha.MenuItemId.ToString()), ("Name", "Alpha Feast"),
            ("Description", "New description"), ("BasePrice", "100"),
            ("MinimumOrderQuantity", "10"), ("IsAvailable", "true"));

    private static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client, string url, string? photoField, params (string Name, string Value)[] fields)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(await client.TokenAsync()), "__RequestVerificationToken" }
        };

        foreach (var (name, value) in fields)
        {
            form.Add(new StringContent(value), name);
        }

        if (photoField != null)
        {
            var file = new ByteArrayContent(Png);
            file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(file, photoField, "photo.png");
        }

        return await client.PostAsync(url, form);
    }

    private Task<int> GiveAlphaItsOwnPhotoAsync() => App.DbAsync(db => db.MenuItems
        .Where(m => m.MenuItemId == World.Alpha.MenuItemId)
        .ExecuteUpdateAsync(s => s.SetProperty(m => m.ImagePath, OwnPhoto)));

    private Task<string?> AlphaPhotoAsync() => App.DbAsync(db => db.MenuItems
        .Where(m => m.MenuItemId == World.Alpha.MenuItemId).Select(m => (string?)m.ImagePath).SingleAsync());
}
