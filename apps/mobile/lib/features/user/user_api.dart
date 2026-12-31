import 'package:mobile/core/api_config.dart';
import 'package:http/http.dart' as http;
import 'dart:convert';
import 'package:mobile/features/user/user.dart';
import 'package:mobile/features/user/user_create.dart';

Future<bool> userExists() async {
  final response = await http
      .get(Uri.parse('$apiUrl/user/api/user/me'), headers: apiHeaders)
      .timeout(const Duration(seconds: 10));

  if (response.statusCode == 404) return false;
  if (response.statusCode == 200) return true;
  throw Exception('Failed to check if user exists: ${response.statusCode}');
}

Future<User> getUser() async {
  final response = await http
      .get(Uri.parse('$apiUrl/user/api/user/me'), headers: apiHeaders)
      .timeout(const Duration(seconds: 10));

  final user = jsonDecode(response.body);

  if (response.statusCode == 200) {
    return User.fromJson(user);
  }
  throw Exception('Failed to get user: ${response.statusCode}');
}

Future<bool> createUser(UserCreate userData) async {
  final response = await http
      .post(
        Uri.parse('$apiUrl/user/api/user/create'),
        headers: apiHeaders,
        body: jsonEncode({
          'firstName': userData.firstName,
          'lastName': userData.lastName,
          'birthDate': userData.dateOfBirth,
          'preferredLanguage': userData.preferredLanguage,
          'phoneNumber': userData.phoneNumber,
        }),
      )
      .timeout(const Duration(seconds: 10));

  if (response.statusCode == 200) return true;
  throw Exception('Failed to create user: ${response.statusCode}');
}
