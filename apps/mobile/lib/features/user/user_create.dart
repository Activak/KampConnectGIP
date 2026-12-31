class UserCreate {
  const UserCreate({
    required this.firstName,
    required this.lastName,
    required this.dateOfBirth,
    required this.preferredLanguage,
    required this.phoneNumber,
  });

  final String firstName;
  final String lastName;
  final String dateOfBirth;
  final String preferredLanguage;
  final String? phoneNumber;

  factory UserCreate.fromJson(Map<String, dynamic> json) {
    return UserCreate(
      firstName: json['firstName'] as String,
      lastName: json['lastName'] as String,
      dateOfBirth: json['dateOfBirth'] as String,
      preferredLanguage: json['preferredLanguage'] as String,
      phoneNumber: json['phoneNumber'] as String?,
    );
  }
}
