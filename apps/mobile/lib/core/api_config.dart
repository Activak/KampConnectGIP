import 'package:mobile/core/auth/auth_service.dart';

const apiUrl = String.fromEnvironment(
  'API_URL',
  defaultValue: 'https://api.kampconnect.be',
);

final apiHeaders = {
  'Content-Type': 'application/json',
  'Authorization': 'Bearer ${authService.accessToken}',
};
