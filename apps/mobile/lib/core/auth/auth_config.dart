class AuthConfig {
  /// De issuer URL voor authenticatie
  static const issuer = String.fromEnvironment(
    'AUTH_URL',
    defaultValue: 'https://auth.kampconnect.be',
  );

  /// Moet overeenkomen met de client ID die is geregistreerd bij Identity
  static const clientId = 'kampconnect-app';

  /// Moet exact overeenkomen met de redirect URI die is geregistreerd bij Identity
  /// en met het scheme van Info.plist en Gradle
  static const redirectUri = 'be.kampconnect.app:/callback';

  /// Moet exact overeenkomen met de post-logout redirect URI die is geregistreerd bij Identity
  static const postLogoutRedirectUri = 'be.kampconnect.app:/logout';

  /// Moet de scopes bevatten die zijn geregistreerd bij Identity voor deze client
  static const scopes = ['openid', 'email', 'roles', 'offline_access'];
}
