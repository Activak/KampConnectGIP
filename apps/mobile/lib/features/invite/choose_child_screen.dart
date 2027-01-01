import 'package:material_ui/material_ui.dart';
import 'package:mobile/core/theme/app_colors.dart';
import 'package:mobile/core/theme/app_text_styles.dart';
import 'package:mobile/core/widgets/app_button.dart';
import 'package:mobile/core/widgets/child_tile.dart';
import 'package:mobile/features/family/add_child_screen.dart';
import 'package:mobile/features/family/add_family_screen.dart';
import 'package:mobile/features/family/family_api.dart';
import 'package:mobile/features/family/family_member.dart';

class ChooseChildScreen extends StatefulWidget {
  const ChooseChildScreen({
    super.key,
    required this.code,
    required this.campName,
  });

  final String code;
  final String campName;

  @override
  State<ChooseChildScreen> createState() => _ChooseChildScreenState();
}

class _ChooseChildScreenState extends State<ChooseChildScreen> {
  late Future<List<FamilyMember>> _children;
  FamilyMember? _selectedChild = null;

  void _refreshChildren() {
    setState(() {
      _children = fetchChildren();
    });
  }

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
              Text('Wie gaat er mee?', style: AppTextStyles.headingLg),
              Text(
                'Kies een kind dat meegaat naar ${widget.campName}',
                style: AppTextStyles.bodySemiBold,
              ),
              Expanded(
                child: SingleChildScrollView(
                  child: Column(
                    spacing: 18,
                    children: [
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
                            return Material(
                              color: Colors.white,
                              shape: RoundedRectangleBorder(
                                /*side: BorderSide(
                                  color: isSelected
                                      ? AppColors.brand600
                                      : AppColors.line,
                                ),*/
                                borderRadius: BorderRadius.circular(22),
                              ),
                              clipBehavior: Clip.antiAlias,
                              child: Column(
                                children: children
                                    .where((child) => child.isActiveChild)
                                    .map(
                                      (child) => Column(
                                        children: [
                                          ChildTile(
                                            child:
                                                '${child.firstName}',
                                            age: child.age == null
                                                ? ''
                                                : '${child.age} jaar',
                                            index: children.indexOf(child),
                                            isSelected: _selectedChild == null ? false : child.userId == _selectedChild!.userId,
                                            onTap: () => {
                                              setState(() {
                                                _selectedChild = child;
                                              })
                                            },
                                          ),
                                          if (child != children.last)
                                            Divider(
                                              height: 1,
                                              color: AppColors.line,
                                            ),
                                        ],
                                      ),
                                    )
                                    .toList(),
                              ),
                            );
                          } else {
                            return Text('Geen actieve kinderen gevonden');
                          }
                        },
                      ),
                      AppButton(
                        label: 'Kind toevoegen',
                        icon: Icon(Icons.add_circle_outline, size: 22,),
                        onPressed: () async {
                          final familyId = await fetchFamilyId();

                          if (!context.mounted) return;

                          if (familyId != null) {
                            await Navigator.push(
                              context,
                              MaterialPageRoute(
                                builder: (context) =>
                                    AddChildScreen(familyId: familyId, isChild: false),
                              ),
                            );
                            _refreshChildren();
                          } else {
                            await Navigator.push(
                              context,
                              MaterialPageRoute(
                                builder: (context) => AddFamilyScreen(),
                              ),
                            );
                          }
                        },
                      ),
                    ],
                  ),
                ),
              ),
              _selectedChild != null ? 
              AppButton(
                label: 'Inschrijving aanvragen', 
                primary: true, 
                onPressed: () {}) 
                : SizedBox() 
            ],
          ),
        ),
      ),
    );
  }
}
