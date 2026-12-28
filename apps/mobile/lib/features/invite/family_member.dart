class FamilyMember {
  const FamilyMember({
    required this.userId,
    required this.firstName,
    required this.lastName,
    required this.isActiveChild,
  });

  final String userId;
  final String firstName;
  final String lastName;
  final bool isActiveChild;

  get isActive => isActiveChild;

  factory FamilyMember.fromJson(Map<String, dynamic> json) => FamilyMember(
    userId: json['userId'] as String,
    firstName: json['firstName'] as String,
    lastName: json['lastName'] as String,
    isActiveChild: json['isActiveChild'] as bool,
  );
}
