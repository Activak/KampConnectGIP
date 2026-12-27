import 'dart:convert';
import 'package:http/http.dart' as http;
import 'invite_preview.dart';

const _apiUrl = String.fromEnvironment(
  'API_URL',
  defaultValue: 'http://localhost:5246'
);

Future<InvitePreview?> fetchInvitePreview(String code) async {
  final response = await http
    .get(Uri.parse('$_apiUrl/camp/api/join/$code'))
    .timeout(const Duration(seconds: 10));
  
  if (response.statusCode == 404) return null;
  if (response.statusCode != 200) {
    throw Exception('Onverwacht antwoord: ${response.statusCode}');
  }
  return InvitePreview.fromJson(jsonDecode(response.body));
}