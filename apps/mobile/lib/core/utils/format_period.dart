const _months = [
  'januari',
  'februari',
  'maart',
  'april',
  'mei',
  'juni',
  'juli',
  'augustus',
  'september',
  'oktober',
  'november',
  'december',
];

String formatPeriod(DateTime start, DateTime end) {
  final endText = '${end.day} ${_months[end.month - 1]} ${end.year}';

  if (start.month == end.month && start.year == end.year) {
    return '${start.day} – $endText';
  }

  return '${start.day} ${_months[start.month - 1]} ${start.year == end.year ? '' : '${start.year} '}– $endText';
}
