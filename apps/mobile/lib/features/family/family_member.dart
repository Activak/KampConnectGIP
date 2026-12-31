class FamilyMember {
  const FamilyMember({
    required this.userId,
    required this.firstName,
    required this.lastName,
    required this.roleType,
    required this.status,
    this.birthDate,
  });

  final String userId;
  final String firstName;
  final String lastName;
  final int roleType;
  final int status;

  /// Enkel ingevuld bij kinderen.
  final DateTime? birthDate;

  bool get isActiveChild => roleType == 2 && status == 2;

  /// Leeftijd in jaren; null als de geboortedatum niet gekend is.
  int? get age {
    final birthDate = this.birthDate;
    if (birthDate == null) return null;

    final today = DateTime.now();
    var age = today.year - birthDate.year;
    // Nog niet jarig geweest dit jaar
    if (today.month < birthDate.month ||
        (today.month == birthDate.month && today.day < birthDate.day)) {
      age--;
    }
    return age;
  }

  factory FamilyMember.fromJson(Map<String, dynamic> json) => FamilyMember(
    userId: json['userId'] as String,
    firstName: json['firstName'] as String,
    lastName: json['lastName'] as String,
    roleType: json['roleType'] as int,
    status: json['status'] as int,
    birthDate: json['birthDate'] == null
        ? null
        : DateTime.parse(json['birthDate'] as String),
  );
}
