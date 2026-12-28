class InvitePreview {
  const InvitePreview({
    required this.campName,
    required this.description,
    required this.startDate,
    required this.endDate,
    required this.location,
  });

  final String campName;
  final String? description;
  final DateTime startDate;
  final DateTime endDate;
  final String? location;

  factory InvitePreview.fromJson(Map<String, dynamic> json) => InvitePreview(
    campName: json['campName'] as String,
    description: json['description'] as String?,
    startDate: DateTime.parse(json['startDate'] as String),
    endDate: DateTime.parse(json['endDate'] as String),
    location: json['location'] as String?,
  );
}
