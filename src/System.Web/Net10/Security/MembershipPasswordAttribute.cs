// 4.8's MembershipPasswordAttribute, ported from reference source: validates a password against the length, non-alphanumeric
// and strength-regex rules of the default membership provider (or the values set on the attribute), with localizable messages.
#nullable disable
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace System.Web.Security {
  [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
  public class MembershipPasswordAttribute : ValidationAttribute {
    int? _minRequiredPasswordLength;
    int? _minRequiredNonAlphanumericCharacters;
    string _passwordStrengthRegularExpression;
    Type _resourceType;
    readonly LocalizableString _minPasswordLengthError = new("MinPasswordLengthError");
    readonly LocalizableString _minNonAlphanumericCharactersError = new("MinNonAlphanumericCharactersError");
    readonly LocalizableString _passwordStrengthError = new("PasswordStrengthError");

    public MembershipPasswordAttribute() { }

    public int MinRequiredPasswordLength {
      get => _minRequiredPasswordLength ?? Membership.Provider.MinRequiredPasswordLength;
      set => _minRequiredPasswordLength = value;
    }

    public int MinRequiredNonAlphanumericCharacters {
      get => _minRequiredNonAlphanumericCharacters ?? Membership.Provider.MinRequiredNonAlphanumericCharacters;
      set => _minRequiredNonAlphanumericCharacters = value;
    }

    public string PasswordStrengthRegularExpression {
      get => _passwordStrengthRegularExpression ?? Membership.Provider.PasswordStrengthRegularExpression;
      set => _passwordStrengthRegularExpression = value;
    }

    public Type ResourceType {
      get => _resourceType;
      set {
        if (_resourceType != value) {
          _resourceType = value;
          _minPasswordLengthError.ResourceType = value;
          _minNonAlphanumericCharactersError.ResourceType = value;
          _passwordStrengthError.ResourceType = value;
        }
      }
    }

    public string MinPasswordLengthError { get => _minPasswordLengthError.Value; set => _minPasswordLengthError.Value = value; }
    public string MinNonAlphanumericCharactersError { get => _minNonAlphanumericCharactersError.Value; set => _minNonAlphanumericCharactersError.Value = value; }
    public string PasswordStrengthError { get => _passwordStrengthError.Value; set => _passwordStrengthError.Value = value; }

    // The timeout for the regex used to check password strength.
    public int? PasswordStrengthRegexTimeout { get; set; }

    protected override ValidationResult IsValid(object value, ValidationContext validationContext) {
      string valueAsString = value as string;
      string name = validationContext != null ? validationContext.DisplayName : string.Empty;
      string[] memberNames = validationContext != null ? new[] { validationContext.MemberName } : null;

      if (string.IsNullOrEmpty(valueAsString)) return ValidationResult.Success;

      if (valueAsString.Length < MinRequiredPasswordLength)
        return new ValidationResult(FormatErrorMessage(GetMinPasswordLengthError(), name, MinRequiredPasswordLength), memberNames);

      int nonAlphanumericCharacters = valueAsString.Count(c => !char.IsLetterOrDigit(c));
      if (nonAlphanumericCharacters < MinRequiredNonAlphanumericCharacters)
        return new ValidationResult(FormatErrorMessage(GetMinNonAlphanumericCharactersError(), name, MinRequiredNonAlphanumericCharacters), memberNames);

      string passwordStrengthRegularExpression = PasswordStrengthRegularExpression;
      if (passwordStrengthRegularExpression != null) {
        Regex passwordStrengthRegex;
        try {
          // 4.8's RegexUtil.CreateRegex: a timeout guards against malicious input.
          passwordStrengthRegex = PasswordStrengthRegexTimeout is int ms
            ? new Regex(passwordStrengthRegularExpression, RegexOptions.None, TimeSpan.FromMilliseconds(ms))
            : new Regex(passwordStrengthRegularExpression, RegexOptions.None);
        }
        catch (ArgumentException ex) {
          throw new InvalidOperationException(MembershipSR.MembershipPasswordAttribute_InvalidRegularExpression, ex);
        }
        if (!passwordStrengthRegex.IsMatch(valueAsString))
          return new ValidationResult(FormatErrorMessage(GetPasswordStrengthError(), name, additionalArgument: string.Empty), memberNames);
      }
      return ValidationResult.Success;
    }

    public override string FormatErrorMessage(string name) => FormatErrorMessage(ErrorMessageString, name, string.Empty);

    string GetMinPasswordLengthError() => _minPasswordLengthError.GetLocalizableValue() ?? MembershipSR.MembershipPasswordAttribute_InvalidPasswordLength;
    string GetMinNonAlphanumericCharactersError() => _minNonAlphanumericCharactersError.GetLocalizableValue() ?? MembershipSR.MembershipPasswordAttribute_InvalidPasswordNonAlphanumericCharacters;
    string GetPasswordStrengthError() => _passwordStrengthError.GetLocalizableValue() ?? MembershipSR.MembershipPasswordAttribute_InvalidPasswordStrength;

    static string FormatErrorMessage(string errorMessageString, string name, object additionalArgument)
      => string.Format(CultureInfo.CurrentCulture, errorMessageString, name, additionalArgument);

    // 4.8's System.ComponentModel.DataAnnotations.LocalizableString (System.Web copy).
    sealed class LocalizableString {
      readonly string _propertyName;
      string _propertyValue;
      Type _resourceType;
      Func<string> _cachedResult;

      public LocalizableString(string propertyName) { _propertyName = propertyName; }

      public string Value {
        get => _propertyValue;
        set { if (_propertyValue != value) { _cachedResult = null; _propertyValue = value; } }
      }

      public Type ResourceType {
        get => _resourceType;
        set { if (_resourceType != value) { _cachedResult = null; _resourceType = value; } }
      }

      public string GetLocalizableValue() {
        if (_cachedResult == null) {
          if (_propertyValue == null || _resourceType == null) {
            _cachedResult = () => _propertyValue;
          }
          else {
            PropertyInfo property = _resourceType.GetProperty(_propertyValue);
            bool badlyConfigured = !_resourceType.IsVisible || property == null || property.PropertyType != typeof(string);
            if (!badlyConfigured) {
              MethodInfo getter = property.GetGetMethod();
              badlyConfigured = getter == null || !(getter.IsPublic && getter.IsStatic);
            }
            if (badlyConfigured) {
              string exceptionMessage = string.Format(CultureInfo.CurrentCulture, MembershipSR.LocalizableString_LocalizationFailed, _propertyName, _resourceType.FullName, _propertyValue);
              _cachedResult = () => throw new InvalidOperationException(exceptionMessage);
            }
            else {
              _cachedResult = () => (string)property.GetValue(null, null);
            }
          }
        }
        return _cachedResult();
      }
    }
  }
}
