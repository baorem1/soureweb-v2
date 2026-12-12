import 'dart:async';

import 'package:material_ui/material_ui.dart';

import '../../data/models/course_category.dart';
import '../../data/models/mobile_course.dart';
import '../../data/services/course_api_service.dart';
import '../../../orders/data/services/order_api_service.dart';
import '../widgets/course_card.dart';
import 'course_detail_page.dart';

class CourseExplorePage extends StatefulWidget {
  const CourseExplorePage({
    this.apiService,
    this.accessToken,
    this.orderApiService,
    super.key,
  });

  final CourseApiService? apiService;
  final String? accessToken;
  final OrderApiService? orderApiService;

  @override
  State<CourseExplorePage> createState() => _CourseExplorePageState();
}

class _CourseExplorePageState extends State<CourseExplorePage> {
  late final CourseApiService _apiService;
  late final bool _ownsApiService;
  final _searchController = TextEditingController();
  Timer? _searchDebounce;

  List<MobileCourse> _courses = [];
  List<CourseCategory> _categories = [];
  int _totalCount = 0;
  int? _selectedCategoryId;
  int? _selectedLevel;
  String? _selectedPriceFilter;
  int _page = 1;
  int _requestSequence = 0;
  bool _isLoading = true;
  bool _isLoadingMore = false;
  bool _hasMore = false;
  String? _errorMessage;

  @override
  void initState() {
    super.initState();
    _apiService = widget.apiService ?? CourseApiService();
    _ownsApiService = widget.apiService == null;
    _loadCourses();
  }

  @override
  void dispose() {
    _searchDebounce?.cancel();
    _searchController.dispose();
    if (_ownsApiService) _apiService.close();
    super.dispose();
  }

  Future<void> _loadCourses({bool loadMore = false}) async {
    if (loadMore && (_isLoading || _isLoadingMore || !_hasMore)) return;

    final requestSequence = ++_requestSequence;
    final requestedPage = loadMore ? _page + 1 : 1;
    setState(() {
      if (loadMore) {
        _isLoadingMore = true;
      } else {
        _isLoading = true;
        _isLoadingMore = false;
        _errorMessage = null;
      }
    });

    try {
      final catalog = await _apiService.getCatalog(
        search: _searchController.text,
        categoryId: _selectedCategoryId,
        level: _selectedLevel,
        priceFilter: _selectedPriceFilter,
        page: requestedPage,
      );
      if (!mounted || requestSequence != _requestSequence) return;

      setState(() {
        _courses = loadMore
            ? [..._courses, ...catalog.courses]
            : catalog.courses;
        _categories = catalog.categories;
        _page = catalog.page;
        _totalCount = catalog.totalCount;
        _hasMore = _courses.length < catalog.totalCount;
        _errorMessage = null;
      });
    } on CourseApiException catch (error) {
      if (!mounted || requestSequence != _requestSequence) return;
      setState(() => _errorMessage = error.message);
    } finally {
      if (mounted && requestSequence == _requestSequence) {
        setState(() {
          _isLoading = false;
          _isLoadingMore = false;
        });
      }
    }
  }

  void _onSearchChanged(String _) {
    setState(() {});
    _searchDebounce?.cancel();
    _searchDebounce = Timer(
      const Duration(milliseconds: 350),
      () => _loadCourses(),
    );
  }

  void _selectCategory(int? categoryId) {
    setState(() => _selectedCategoryId = categoryId);
    _loadCourses();
  }

  void _selectLevel(int? level) {
    setState(() => _selectedLevel = level);
    _loadCourses();
  }

  void _selectPriceFilter(String? priceFilter) {
    setState(() => _selectedPriceFilter = priceFilter);
    _loadCourses();
  }

  void _openCourse(MobileCourse course) {
    Navigator.of(context).push(
      MaterialPageRoute<void>(
        builder: (_) => CourseDetailPage(
          courseId: course.id,
          apiService: _apiService,
          accessToken: widget.accessToken,
          orderApiService: widget.orderApiService,
        ),
      ),
    );
  }

  Future<void> _openFilterSheet() async {
    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.white,
      shape: const RoundedRectangleBorder(
        borderRadius: BorderRadius.vertical(top: Radius.circular(24)),
      ),
      builder: (sheetContext) {
        return StatefulBuilder(
          builder: (context, setSheetState) {
            void updateCategory(int? value) {
              setSheetState(() => _selectedCategoryId = value);
              _selectCategory(value);
            }

            void updateLevel(int? value) {
              setSheetState(() => _selectedLevel = value);
              _selectLevel(value);
            }

            void updatePrice(String? value) {
              setSheetState(() => _selectedPriceFilter = value);
              _selectPriceFilter(value);
            }

            return SafeArea(
              top: false,
              child: Padding(
                padding: const EdgeInsets.fromLTRB(20, 10, 20, 20),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Center(
                      child: Container(
                        width: 42,
                        height: 4,
                        decoration: BoxDecoration(
                          color: const Color(0xFFCBD5E1),
                          borderRadius: BorderRadius.circular(99),
                        ),
                      ),
                    ),
                    const SizedBox(height: 14),
                    const Text(
                      'Bộ lọc khóa học',
                      style: TextStyle(
                        color: Color(0xFF172B4D),
                        fontSize: 20,
                        fontWeight: FontWeight.w800,
                      ),
                    ),
                    const SizedBox(height: 18),
                    const Text(
                      'Cấp độ',
                      style: TextStyle(fontWeight: FontWeight.w700),
                    ),
                    const SizedBox(height: 8),
                    Wrap(
                      spacing: 8,
                      runSpacing: 8,
                      children: [
                        _FilterChip(
                          label: 'Tất cả',
                          selected: _selectedLevel == null,
                          onSelected: (_) => updateLevel(null),
                        ),
                        _FilterChip(
                          label: 'Cơ bản',
                          selected: _selectedLevel == 0,
                          onSelected: (_) => updateLevel(0),
                        ),
                        _FilterChip(
                          label: 'Trung cấp',
                          selected: _selectedLevel == 1,
                          onSelected: (_) => updateLevel(1),
                        ),
                        _FilterChip(
                          label: 'Nâng cao',
                          selected: _selectedLevel == 2,
                          onSelected: (_) => updateLevel(2),
                        ),
                      ],
                    ),
                    const SizedBox(height: 16),
                    const Text(
                      'Mức giá',
                      style: TextStyle(fontWeight: FontWeight.w700),
                    ),
                    const SizedBox(height: 8),
                    Wrap(
                      spacing: 8,
                      runSpacing: 8,
                      children: [
                        _FilterChip(
                          label: 'Tất cả',
                          selected: _selectedPriceFilter == null,
                          onSelected: (_) => updatePrice(null),
                        ),
                        _FilterChip(
                          label: 'Miễn phí',
                          selected: _selectedPriceFilter == 'free',
                          onSelected: (_) => updatePrice('free'),
                        ),
                        _FilterChip(
                          label: 'Combo',
                          selected: _selectedPriceFilter == 'combo',
                          onSelected: (_) => updatePrice('combo'),
                        ),
                        _FilterChip(
                          label: 'Đến 99.000đ',
                          selected: _selectedPriceFilter == '99k',
                          onSelected: (_) => updatePrice('99k'),
                        ),
                        _FilterChip(
                          label: '99–149.000đ',
                          selected: _selectedPriceFilter == '149k',
                          onSelected: (_) => updatePrice('149k'),
                        ),
                        _FilterChip(
                          label: '149–199.000đ',
                          selected: _selectedPriceFilter == '199k',
                          onSelected: (_) => updatePrice('199k'),
                        ),
                        _FilterChip(
                          label: 'Trên 199.000đ',
                          selected: _selectedPriceFilter == 'over199k',
                          onSelected: (_) => updatePrice('over199k'),
                        ),
                      ],
                    ),
                    const SizedBox(height: 16),
                    const Text(
                      'Danh mục',
                      style: TextStyle(fontWeight: FontWeight.w700),
                    ),
                    const SizedBox(height: 8),
                    Wrap(
                      spacing: 8,
                      runSpacing: 8,
                      children: [
                        _FilterChip(
                          label: 'Tất cả',
                          selected: _selectedCategoryId == null,
                          onSelected: (_) => updateCategory(null),
                        ),
                        ..._categories.map(
                          (category) => _FilterChip(
                            label: category.name,
                            selected: _selectedCategoryId == category.id,
                            onSelected: (_) => updateCategory(category.id),
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 20),
                    FilledButton(
                      onPressed: () => Navigator.pop(sheetContext),
                      style: FilledButton.styleFrom(
                        minimumSize: const Size.fromHeight(50),
                        shape: RoundedRectangleBorder(
                          borderRadius: BorderRadius.circular(14),
                        ),
                      ),
                      child: const Text('Áp dụng'),
                    ),
                  ],
                ),
              ),
            );
          },
        );
      },
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: const Color(0xFFF7F9FC),
      appBar: AppBar(
        title: const Text(
          'Khám phá khóa học',
          style: TextStyle(fontWeight: FontWeight.w800),
        ),
        actions: [
          IconButton(
            tooltip: 'Bộ lọc',
            onPressed: _openFilterSheet,
            icon: const Icon(Icons.tune_rounded),
          ),
        ],
      ),
      body: SafeArea(
        child: _isLoading && _courses.isEmpty
            ? const Center(child: CircularProgressIndicator())
            : _errorMessage != null && _courses.isEmpty
            ? _ErrorState(message: _errorMessage!, onRetry: _loadCourses)
            : RefreshIndicator(
                onRefresh: _loadCourses,
                child: ListView(
                  padding: const EdgeInsets.fromLTRB(16, 10, 16, 24),
                  children: [
                    TextField(
                      controller: _searchController,
                      onChanged: _onSearchChanged,
                      textInputAction: TextInputAction.search,
                      decoration: InputDecoration(
                        hintText: 'Tìm khóa học hoặc giảng viên',
                        prefixIcon: const Icon(
                          Icons.search_rounded,
                          color: Color(0xFF1757B8),
                        ),
                        suffixIcon: _searchController.text.isEmpty
                            ? null
                            : IconButton(
                                tooltip: 'Xóa tìm kiếm',
                                onPressed: () {
                                  _searchController.clear();
                                  _loadCourses();
                                },
                                icon: const Icon(Icons.close_rounded),
                              ),
                        filled: true,
                        fillColor: Colors.white,
                        border: OutlineInputBorder(
                          borderRadius: BorderRadius.circular(16),
                          borderSide: BorderSide.none,
                        ),
                        enabledBorder: OutlineInputBorder(
                          borderRadius: BorderRadius.circular(16),
                          borderSide: const BorderSide(
                            color: Color(0xFFE2E8F0),
                          ),
                        ),
                        focusedBorder: OutlineInputBorder(
                          borderRadius: BorderRadius.circular(16),
                          borderSide: const BorderSide(
                            color: Color(0xFF1757B8),
                            width: 1.5,
                          ),
                        ),
                      ),
                    ),
                    const SizedBox(height: 16),
                    SingleChildScrollView(
                      scrollDirection: Axis.horizontal,
                      child: Row(
                        children: [
                          _FilterChip(
                            label: 'Tất cả',
                            selected: _selectedCategoryId == null,
                            onSelected: (_) => _selectCategory(null),
                          ),
                          ..._categories
                              .take(6)
                              .map(
                                (category) => _FilterChip(
                                  label: category.name,
                                  selected: _selectedCategoryId == category.id,
                                  onSelected: (_) =>
                                      _selectCategory(category.id),
                                ),
                              ),
                        ],
                      ),
                    ),
                    const SizedBox(height: 18),
                    Row(
                      children: [
                        Expanded(
                          child: Text(
                            '$_totalCount khóa học',
                            style: const TextStyle(
                              color: Color(0xFF172B4D),
                              fontSize: 18,
                              fontWeight: FontWeight.w800,
                            ),
                          ),
                        ),
                        TextButton.icon(
                          onPressed: _openFilterSheet,
                          icon: const Icon(Icons.tune_rounded, size: 18),
                          label: const Text('Lọc'),
                          style: TextButton.styleFrom(
                            foregroundColor: const Color(0xFF1757B8),
                          ),
                        ),
                      ],
                    ),
                    if (_errorMessage != null) ...[
                      const SizedBox(height: 12),
                      _InlineError(message: _errorMessage!),
                    ],
                    if (_courses.isEmpty && !_isLoading)
                      const Padding(
                        padding: EdgeInsets.symmetric(vertical: 40),
                        child: Center(
                          child: Text(
                            'Không tìm thấy khóa học phù hợp.',
                            style: TextStyle(color: Color(0xFF64748B)),
                          ),
                        ),
                      )
                    else ...[
                      const SizedBox(height: 12),
                      ..._courses.map(
                        (course) => Padding(
                          padding: const EdgeInsets.only(bottom: 14),
                          child: CourseCard(
                            course: course,
                            onTap: () => _openCourse(course),
                          ),
                        ),
                      ),
                    ],
                    if (_isLoading && _courses.isNotEmpty)
                      const Padding(
                        padding: EdgeInsets.all(16),
                        child: Center(child: CircularProgressIndicator()),
                      ),
                    if (_hasMore && !_isLoading)
                      Padding(
                        padding: const EdgeInsets.only(top: 4),
                        child: OutlinedButton(
                          onPressed: _isLoadingMore
                              ? null
                              : () => _loadCourses(loadMore: true),
                          child: Text(
                            _isLoadingMore ? 'Đang tải...' : 'Tải thêm',
                          ),
                        ),
                      ),
                  ],
                ),
              ),
      ),
    );
  }
}

class _FilterChip extends StatelessWidget {
  const _FilterChip({
    required this.label,
    required this.selected,
    required this.onSelected,
  });

  final String label;
  final bool selected;
  final ValueChanged<bool> onSelected;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(right: 8),
      child: ChoiceChip(
        label: Text(label),
        selected: selected,
        onSelected: onSelected,
      ),
    );
  }
}

class _ErrorState extends StatelessWidget {
  const _ErrorState({required this.message, required this.onRetry});

  final String message;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(28),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            const Icon(
              Icons.cloud_off_rounded,
              color: Color(0xFF64748B),
              size: 48,
            ),
            const SizedBox(height: 12),
            Text(message, textAlign: TextAlign.center),
            const SizedBox(height: 16),
            FilledButton(onPressed: onRetry, child: const Text('Thử lại')),
          ],
        ),
      ),
    );
  }
}

class _InlineError extends StatelessWidget {
  const _InlineError({required this.message});

  final String message;

  @override
  Widget build(BuildContext context) {
    return Text(message, style: const TextStyle(color: Color(0xFFB42318)));
  }
}
