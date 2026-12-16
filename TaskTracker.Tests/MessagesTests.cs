using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using Microsoft.AspNetCore.Identity;
using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Localization;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>Every server message exists in all three languages, and the English is what it was.</summary>
public class MessagesTests
{
    private static T In<T>(string language, Func<T> read)
    {
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        try
        {
            return read();
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    private static object? Sample(Type type) =>
        type == typeof(int) ? 5
        : type == typeof(double) ? 1.5
        : type == typeof(decimal) ? 1.5m
        : type == typeof(string) ? "Sample"
        : type == typeof(char) ? '/'
        : type == typeof(DateTime) ? new DateTime(2026, 11, 24, 9, 0, 0)
        : type == typeof(IReadOnlyList<int>) ? new[] { 1, 2 }
        : type == typeof(StatusType) ? StatusType.Cancelled
        : type == typeof(RefKind) ? RefKind.Task
        : throw new NotSupportedException($"No sample for {type}: add one.");

    public static TheoryData<string> Members()
    {
        var data = new TheoryData<string>();
        var flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
        foreach (var name in typeof(Messages).GetProperties(flags).Select(p => p.Name)
                     .Concat(typeof(Messages).GetMethods(flags).Where(m => !m.IsSpecialName).Select(m => m.Name)))
            data.Add(name);
        return data;
    }

    private static string Read(string name)
    {
        var flags = BindingFlags.Public | BindingFlags.Static;
        if (typeof(Messages).GetProperty(name, flags) is { } property) return (string)property.GetValue(null)!;
        var method = typeof(Messages).GetMethod(name, flags)!;
        return (string)method.Invoke(null, method.GetParameters().Select(p => Sample(p.ParameterType)).ToArray())!;
    }

    // "Link 5: url …" is Dutch as it stands: the word is the same and url is the API's field name.
    private static readonly string[] SameInDutch = [nameof(Messages.LinkUrl), nameof(Messages.LinkThumbnail)];

    [Theory]
    [MemberData(nameof(Members))]
    public void Every_message_is_in_all_three_languages(string name)
    {
        var english = In("en", () => Read(name));
        var dutch = In("nl", () => Read(name));
        var french = In("fr", () => Read(name));

        Assert.All(new[] { english, dutch, french }, text => Assert.False(string.IsNullOrWhiteSpace(text)));
        if (!SameInDutch.Contains(name)) Assert.NotEqual(english, dutch);
        Assert.NotEqual(english, french);
    }

    // The framework's own words, which English answers had before there were other languages.
    [Fact]
    public void The_English_validation_messages_are_the_frameworks_own()
    {
        In("en", () =>
        {
            (ValidationAttribute Attribute, string Ours)[] pairs =
            [
                (new RequiredAttribute(), Messages.RequiredField),
                (new StringLengthAttribute(9), Messages.StringLengthField),
                (new MaxLengthAttribute(9), Messages.MaxLengthField),
                (new MinLengthAttribute(9), Messages.MinLengthField),
                (new RangeAttribute(1, 9), Messages.RangeField),
                (new EnumDataTypeAttribute(typeof(StatusType)), Messages.InvalidField),
            ];
            foreach (var (attribute, ours) in pairs)
            {
                var framework = attribute.FormatErrorMessage("Name");
                var worded = (ValidationAttribute)attribute.GetType().GetConstructors()[0].Invoke(
                    attribute switch
                    {
                        StringLengthAttribute or MaxLengthAttribute or MinLengthAttribute => new object[] { 9 },
                        RangeAttribute => [1, 9],
                        EnumDataTypeAttribute => [typeof(StatusType)],
                        _ => [],
                    });
                worded.ErrorMessage = ours;
                Assert.Equal(framework, worded.FormatErrorMessage("Name"));
            }
            return true;
        });
    }

    [Fact]
    public void The_English_identity_messages_are_the_frameworks_own()
    {
        var framework = new IdentityErrorDescriber();
        var ours = new LocalizedIdentityErrors();

        static string[] All(IdentityErrorDescriber d) =>
        [
            d.DefaultError().Description, d.ConcurrencyFailure().Description, d.PasswordMismatch().Description,
            d.InvalidToken().Description, d.InvalidUserName("a").Description, d.InvalidEmail("a").Description,
            d.DuplicateUserName("a").Description, d.DuplicateEmail("a").Description, d.PasswordTooShort(12).Description,
            d.PasswordRequiresUniqueChars(3).Description, d.PasswordRequiresNonAlphanumeric().Description,
            d.PasswordRequiresDigit().Description, d.PasswordRequiresLower().Description, d.PasswordRequiresUpper().Description,
        ];

        In("en", () =>
        {
            Assert.Equal(All(framework), All(ours));
            return true;
        });
        In("nl", () =>
        {
            Assert.All(All(framework).Zip(All(ours)), pair => Assert.NotEqual(pair.First, pair.Second));
            return true;
        });
    }
}
