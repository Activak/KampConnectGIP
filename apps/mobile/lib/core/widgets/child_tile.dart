import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_text_styles.dart';
import 'package:mobile/core/theme/app_colors.dart';

class ChildTile extends StatelessWidget {
  const ChildTile({
    super.key,
    required this.child,
    required this.age,
    required this.onTap,
    this.isSelected = false,
    this.index = 0,
  });

  final String child;
  final String age;
  final int index;
  final bool isSelected;
  final VoidCallback onTap;

  String _getInitials() {
    final names = child.split(' ');
    if (names.where((n) => n.isNotEmpty).toList().length >= 2) {
      return '${names[0][0]}${names[1][0]}';
    } else if (names.where((n) => n.isNotEmpty).toList().isNotEmpty) {
      return names.where((n) => n.isNotEmpty).toList()[0][0];
    }
    return '';
  }

  @override
  Widget build(BuildContext context) {
    return InkWell(
      onTap: onTap,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(20, 0, 20, 0),
        child: Row(
          children: [
            CircleAvatar(
              radius: 24,
              child: isSelected ?  
              
              Icon(Icons.check_circle, color: Colors.white) :
              
              Text(
                _getInitials(),
                style: AppTextStyles.bodyLg.copyWith(color: Colors.white),
              ) ,
              backgroundColor:
                  AppColors.accentColors[index % AppColors.accentColors.length],
            ),
            Expanded(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(child, style: AppTextStyles.bodyLg),
                    Text(age, style: AppTextStyles.ink2),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
