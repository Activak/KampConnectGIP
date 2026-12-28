class FamilyMember {
  const FamilyMember({
    required this.userId,
    required this.firstName,
    required this.lastName,
    required this.roleType,
    required this.status,
  });

  final String userId;
  final String firstName;
  final String lastName;
  final int roleType;
  final int status;

  bool get isActiveChild => roleType == 2 && status == 2;

  factory FamilyMember.fromJson(Map<String, dynamic> json) => FamilyMember(
    userId: json['userId'] as String,
    firstName: json['firstName'] as String,
    lastName: json['lastName'] as String,
    roleType: json['roleType'] as int,
    status: json['status'] as int,
  );
}
