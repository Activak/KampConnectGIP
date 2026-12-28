import 'package:flutter/foundation.dart';
import 'package:flutter_appauth/flutter_appauth.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'auth_config.dart';

enum SessionResult { restored, signedOut, offline }

class AuthService {
  final FlutterAppAuth _appAuth = FlutterAppAuth();
  final FlutterSecureStorage _secureStorage = const FlutterSecureStorage();
  static const _refreshTokenKey = 'refresh_token';

  String? _accessToken;
  String? _idToken;

  String? get accessToken => _accessToken;

  Future<bool> login() async {
    try {
      final result = await _appAuth.authorizeAndExchangeCode(
        AuthorizationTokenRequest(
          AuthConfig.clientId,
          AuthConfig.redirectUri,
          issuer: AuthConfig.issuer,
          scopes: AuthConfig.scopes,
        ),
      );

      if (result.accessToken != null && result.refreshToken != null) {
        _accessToken = result.accessToken;
        _idToken = result.idToken;
        await _secureStorage.write(
          key: _refreshTokenKey,
          value: result.refreshToken,
        );
        return true;
      }

      if (result.refreshToken == null) {
        debugPrint('No refresh token available');
      }

      if (result.accessToken == null) {
        debugPrint('No access token available');
      }
    } on FlutterAppAuthUserCancelledException catch (e) {
      debugPrint('Login cancelled by user: $e');
    } on Exception catch (e) {
      debugPrint('Login failed: $e');
    }

    return false;
  }

  Future<SessionResult> tryRestoreSession() async {
    final String? refreshToken = await _secureStorage.read(
      key: _refreshTokenKey,
    );

    if (refreshToken == null) {
      debugPrint('No refresh token available');
      return SessionResult.signedOut;
    }

    try {
      final tokenRequest = await _appAuth.token(
        TokenRequest(
          AuthConfig.clientId,
          AuthConfig.redirectUri,
          issuer: AuthConfig.issuer,
          refreshToken: refreshToken,
          scopes: AuthConfig.scopes,
        ),
      );

      if (tokenRequest.accessToken != null &&
          tokenRequest.refreshToken != null) {
        _accessToken = tokenRequest.accessToken;
        _idToken = tokenRequest.idToken;
        await _secureStorage.write(
          key: _refreshTokenKey,
          value: tokenRequest.refreshToken,
        );
        return SessionResult.restored;
      } else {
        debugPrint('Failed to refresh access token');
        return SessionResult.signedOut;
      }
    } on FlutterAppAuthPlatformException catch (e) {
      if (e.platformErrorDetails.error ==
          FlutterAppAuthOAuthError.invalidGrant) {
        await _secureStorage.delete(key: _refreshTokenKey);
        return SessionResult.signedOut;
      }
      debugPrint('Failed to refresh token: $e');
      return SessionResult.offline;
    } on Exception catch (e) {
      debugPrint('Failed to refresh token: $e');
      return SessionResult.offline;
    }
  }

  Future<void> logout() async {
    try {
      await _appAuth.endSession(
        EndSessionRequest(
          idTokenHint: _idToken,
          postLogoutRedirectUrl: AuthConfig.postLogoutRedirectUri,
          issuer: AuthConfig.issuer,
        ),
      );
    } catch (e) {
      debugPrint('Logout failed: $e');
    }
    _accessToken = null;
    _idToken = null;
    await _secureStorage.delete(key: _refreshTokenKey);
  }
}

final authService = AuthService();
