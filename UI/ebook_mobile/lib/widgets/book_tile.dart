import 'package:flutter/material.dart';

import '../models/models.dart';
import '../screens/book_details_screen.dart';
import '../screens/reader_screen.dart';
import '../screens/subscription_screen.dart';
import 'book_cover.dart';

class BookTile extends StatelessWidget {
  const BookTile({super.key, required this.book});

  final BookListItem book;

  void _open(BuildContext context, Widget screen) {
    Navigator.of(context).push(MaterialPageRoute(builder: (_) => screen));
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return InkWell(
      onTap: () => _open(context, BookDetailsScreen(bookId: book.id)),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 10),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                BookCover(coverUrl: book.coverUrl),
                const SizedBox(width: 16),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(book.title,
                          style: theme.textTheme.titleMedium, maxLines: 2, overflow: TextOverflow.ellipsis),
                      const SizedBox(height: 2),
                      Text('${book.authorName} • ${book.publishedYear}', style: theme.textTheme.bodyMedium),
                      Text(book.genres.join(', '), style: theme.textTheme.bodySmall),
                    ],
                  ),
                ),
                const SizedBox(width: 8),
                Column(
                  children: [
                    Icon(book.isPremium ? Icons.workspace_premium : Icons.lock_open,
                        color: book.isPremium ? Colors.amber.shade800 : theme.colorScheme.outline),
                    Text(book.isPremium ? 'Premium' : 'Free', style: theme.textTheme.labelSmall),
                    if (book.averageRating != null)
                      Text('★ ${book.averageRating!.toStringAsFixed(1)}', style: theme.textTheme.labelSmall),
                  ],
                ),
              ],
            ),
            if (book.description.isNotEmpty) ...[
              const SizedBox(height: 8),
              Text(book.description, maxLines: 2, overflow: TextOverflow.ellipsis, style: theme.textTheme.bodyMedium),
            ],
            const SizedBox(height: 8),
            Align(
              alignment: Alignment.centerRight,
              child: book.canRead
                  ? FilledButton.tonalIcon(
                      onPressed: () => _open(context, ReaderScreen(bookId: book.id, title: book.title)),
                      icon: const Icon(Icons.menu_book, size: 18),
                      label: const Text('Čitaj'),
                    )
                  : FilledButton.tonalIcon(
                      onPressed: () => _open(context, const SubscriptionScreen()),
                      icon: const Icon(Icons.workspace_premium, size: 18),
                      label: const Text('Aktiviraj pretplatu'),
                    ),
            ),
            const Divider(height: 8),
          ],
        ),
      ),
    );
  }
}
