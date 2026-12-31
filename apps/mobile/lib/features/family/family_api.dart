import 'dart:convert';
import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/api_config.dart';
import 'package:mobile/features/family/family_member.dart';
import 'package:http/http.dart' as http;

// Helper om zeker te zijn dat het antwoord correct is
bool _ensureOk(response, expected) {
  if (response.statusCode == expected) return true;
  if (response.statusCode == 401) {
    debugPrint('Niet geautoriseerd');
    throw Exception('Niet geautoriseerd');
  }
  debugPrint(
    'Onverwacht antwoord: ${response.statusCode} met error ${response.body}',
  );
  throw Exception(
    'Onverwacht antwoord: ${response.statusCode} met error ${response.body}',
  );
}

Future<String?> fetchFamilyId() async {
  final familyResponse = await http
      .get(Uri.parse('$apiUrl/user/api/family'), headers: apiHeaders)
      .timeout(const Duration(seconds: 10));

  if (familyResponse.statusCode == 404) return null;
  try {
    _ensureOk(familyResponse, 200);
  } catch (e) {
    debugPrint('Fout bij ophalen van familie: $e');
    rethrow;
  }

  final families = jsonDecode(familyResponse.body) as List;
  if (families.isEmpty) return null;

  return families.first['familyId'];
}

Future<List<FamilyMember>> fetchChildren() async {
  final familyId = await fetchFamilyId();
  if (familyId == null) return [];

  // Haal de kinderen van het gezin op.
  final childrenResponse = await http
      .get(
        Uri.parse('$apiUrl/user/api/family/$familyId/members'),
        headers: apiHeaders,
      )
      .timeout(const Duration(seconds: 10));

  if (childrenResponse.statusCode == 404) return [];
  _ensureOk(childrenResponse, 200);

  final childrenJson = (jsonDecode(childrenResponse.body) as List)
      .map((json) => FamilyMember.fromJson(json))
      .where((m) => m.isActiveChild)
      .toList();

  return childrenJson;
}

Future<String> createFamily(String name) async {
  final response = await http
      .post(
        Uri.parse('$apiUrl/user/api/family'),
        headers: apiHeaders,
        body: jsonEncode({'name': name}),
      )
      .timeout(const Duration(seconds: 10));
  _ensureOk(response, 201);

  final family = jsonDecode(response.body) as Map<String, dynamic>;
  return family['familyId'];
}

Future<bool> addChild(
  String familyId,
  String firstName,
  String lastName,
  DateTime birthDate,
) async {
  final birthDateString = birthDate.toIso8601String().split('T').first;

  final response = await http
      .post(
        Uri.parse('$apiUrl/user/api/family/$familyId/children'),
        headers: apiHeaders,
        body: jsonEncode({
          'firstName': firstName,
          'lastName': lastName,
          'birthDate': birthDateString,
        }),
      )
      .timeout(const Duration(seconds: 10));
  _ensureOk(response, 200);
  return true;
}

Future<void> joinFamily(String familyCode) async {
  final response = await http
      .post(
        Uri.parse('$apiUrl/user/api/family/join'),
        headers: apiHeaders,
        body: jsonEncode({'familyCode': familyCode}),
      )
      .timeout(const Duration(seconds: 10));
  _ensureOk(response, 200);
}
