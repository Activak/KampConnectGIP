import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_colors.dart';
import 'package:mobile/core/theme/app_text_styles.dart';
import 'package:mobile/features/invite/family_api.dart';
import 'package:mobile/features/invite/family_member.dart';

class ChooseChildScreen extends StatefulWidget {
  const ChooseChildScreen({super.key, required this.code});

  final String code;

  @override
  State<ChooseChildScreen> createState() => _ChooseChildScreenState();
}

class _ChooseChildScreenState extends State<ChooseChildScreen> {
  late final Future<List<FamilyMember>> _children;

  @override
  void initState() {
    super.initState();
    _children = fetchChildren();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: AppColors.bg,
      appBar: AppBar(backgroundColor: AppColors.bg),
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(24, 24, 24, 34),
          child: Column(
            spacing: 20,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                'Kind kiezen voor ${widget.code}',
                style: AppTextStyles.headingLg,
              ),
              FutureBuilder(
                future: _children,
                builder: (context, snapshot) {
                  if (snapshot.connectionState == ConnectionState.waiting) {
                    return CircularProgressIndicator();
                  } else if (snapshot.hasError) {
                    return Text('Error: ${snapshot.error}');
                  } else if (snapshot.hasData) {
                    final children = snapshot.data!;
                    if (children.isEmpty) {
                      return Text('Geen kinderen gevonden');
                    }
                    return Column(
                      children: children
                          .where((child) => child.isActiveChild)
                          .map(
                            (child) => ListTile(
                              title: Text(
                                '${child.firstName} ${child.lastName}',
                              ),
                            ),
                          )
                          .toList(),
                    );
                  } else {
                    return Text('Geen actieve kinderen gevonden');
                  }
                },
              ),
            ],
          ),
        ),
      ),
    );
  }
}
