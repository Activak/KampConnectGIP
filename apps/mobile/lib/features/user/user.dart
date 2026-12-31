enum UserStatus { active, inactive, locked, suspended }

class User {
  const User({
    required this.userId,
    required this.firstName,
    required this.lastName,
    required this.dateOfBirth,
    required this.prefferdLanguage,
    required this.status,
  });

  final String userId;
  final String firstName;
  final String lastName;
  final String dateOfBirth;
  final String prefferdLanguage;
  final UserStatus status;

  factory User.fromJson(Map<String, dynamic> json) => User(
    userId: json['userId'] as String,
    firstName: json['firstName'] as String,
    lastName: json['lastName'] as String,
    dateOfBirth: json['birthDate'] as String,
    prefferdLanguage: json['preferredLanguage'] as String,
    // De backend stuurt een getal en telt vanaf 1
    status: UserStatus.values[(json['status'] as int) - 1],
  );
}
