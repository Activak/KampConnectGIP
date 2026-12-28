import 'dart:convert';
import 'package:mobile/core/api_config.dart';
import 'package:mobile/core/auth/auth_service.dart';
import 'package:mobile/features/invite/family_member.dart';
import 'package:http/http.dart' as http;

Future<List<FamilyMember>> fetchChildren() async {
  final headers = {'Authorization': 'Bearer ${authService.accessToken}'};

  // Haal het gezin van de gebruiker op om het familyId te verkrijgen.
  final familyResponse = await http
      .get(Uri.parse('$apiUrl/user/api/family'), headers: headers)
      .timeout(const Duration(seconds: 10));

  if (familyResponse.statusCode == 404) return [];
  if (familyResponse.statusCode == 401) {
    throw Exception('Niet geautoriseerd');
  }
  if (familyResponse.statusCode != 200) {
    throw Exception('Onverwacht antwoord: ${familyResponse.statusCode}');
  }

  final familyId = jsonDecode(familyResponse.body)['id'];

  // Haal de kinderen van het gezin op.
  final childrenResponse = await http
      .get(
        Uri.parse('$apiUrl/user/api/family/$familyId/members'),
        headers: headers,
      )
      .timeout(const Duration(seconds: 10));

  if (childrenResponse.statusCode == 404) return [];
  if (childrenResponse.statusCode == 401) {
    throw Exception('Niet geautoriseerd');
  }
  if (childrenResponse.statusCode != 200) {
    throw Exception('Onverwacht antwoord: ${childrenResponse.statusCode}');
  }

  final childrenJson = (jsonDecode(childrenResponse.body) as List)
      .map((json) => FamilyMember.fromJson(json))
      .where((m) => m.isActiveChild)
      .toList();

  return childrenJson;
}
