-- Sample stock so every screen has something to show (revision 2026-12-08).
-- Safe to run more than once: it first removes the rows it added before
-- (all of them carry Notes starting 'Sample data').
-- Dates are relative to when it runs, so the dashboard chart always has recent movement.
-- Mix on purpose: High, Normal, Low, Critical and Out of Stock items (default rules: Critical <= 50%, High > 3x).
-- Item 14 (Heat Transfer Vinyl - Black) is left with no stock at all.

USE `sublimationinventory`;

DELETE FROM `stocktransactions` WHERE `Notes` LIKE 'Sample data%';

INSERT INTO `stocktransactions` (`ItemId`,`Type`,`Quantity`,`TransactionDate`,`Source`,`Reason`,`Notes`) VALUES
(1,'In',60,NOW() - INTERVAL 12 DAY,'Blank Apparel Co.',NULL,'Sample data - opening stock'),
(1,'Out',10,NOW() - INTERVAL 5 DAY - INTERVAL 7 MINUTE,NULL,'Used in order','Sample data'),
(1,'Out',5,NOW() - INTERVAL 2 DAY - INTERVAL 7 MINUTE,NULL,'Used in order','Sample data'),
(2,'In',92,NOW() - INTERVAL 12 DAY,'Blank Apparel Co.',NULL,'Sample data - opening stock'),
(2,'Out',12,NOW() - INTERVAL 4 DAY - INTERVAL 14 MINUTE,NULL,'Used in order','Sample data'),
(3,'In',40,NOW() - INTERVAL 12 DAY,'Blank Apparel Co.',NULL,'Sample data - opening stock'),
(3,'Out',20,NOW() - INTERVAL 6 DAY - INTERVAL 21 MINUTE,NULL,'Used in order','Sample data'),
(3,'Out',5,NOW() - INTERVAL 1 DAY - INTERVAL 21 MINUTE,NULL,'Sample','Sample data'),
(4,'In',15,NOW() - INTERVAL 12 DAY,'Blank Apparel Co.',NULL,'Sample data - opening stock'),
(4,'Out',9,NOW() - INTERVAL 3 DAY - INTERVAL 28 MINUTE,NULL,'Used in order','Sample data'),
(5,'In',30,NOW() - INTERVAL 10 DAY,'Jersey Supply PH',NULL,'Sample data - opening stock'),
(5,'Out',5,NOW() - INTERVAL 2 DAY - INTERVAL 35 MINUTE,NULL,'Used in order','Sample data'),
(6,'In',10,NOW() - INTERVAL 10 DAY,'Jersey Supply PH',NULL,'Sample data - opening stock'),
(6,'Out',8,NOW() - INTERVAL 5 DAY - INTERVAL 42 MINUTE,NULL,'Used in order','Sample data'),
(6,'Out',2,NOW() - INTERVAL 1 DAY - INTERVAL 42 MINUTE,NULL,'Damaged','Sample data'),
(7,'In',6,NOW() - INTERVAL 9 DAY,'InkPro Trading',NULL,'Sample data - opening stock'),
(7,'Out',1,NOW() - INTERVAL 3 DAY - INTERVAL 49 MINUTE,NULL,'Used in order','Sample data'),
(8,'In',3,NOW() - INTERVAL 9 DAY,'InkPro Trading',NULL,'Sample data - opening stock'),
(8,'Out',2,NOW() - INTERVAL 4 DAY - INTERVAL 56 MINUTE,NULL,'Used in order','Sample data'),
(9,'In',4,NOW() - INTERVAL 9 DAY,'InkPro Trading',NULL,'Sample data - opening stock'),
(10,'In',4,NOW() - INTERVAL 9 DAY,'InkPro Trading',NULL,'Sample data - opening stock'),
(10,'Out',2,NOW() - INTERVAL 2 DAY - INTERVAL 70 MINUTE,NULL,'Used in order','Sample data'),
(11,'In',17,NOW() - INTERVAL 8 DAY,'PaperWorks',NULL,'Sample data - opening stock'),
(11,'Out',3,NOW() - INTERVAL 6 DAY - INTERVAL 77 MINUTE,NULL,'Used in order','Sample data'),
(11,'Out',2,NOW() - INTERVAL 1 DAY - INTERVAL 77 MINUTE,NULL,'Used in order','Sample data'),
(12,'In',6,NOW() - INTERVAL 8 DAY,'PaperWorks',NULL,'Sample data - opening stock'),
(12,'Out',2,NOW() - INTERVAL 3 DAY - INTERVAL 84 MINUTE,NULL,'Used in order','Sample data'),
(13,'In',6,NOW() - INTERVAL 7 DAY,'Vinyl Depot',NULL,'Sample data - opening stock'),
(15,'In',120,NOW() - INTERVAL 11 DAY,'MugSource Ltd.',NULL,'Sample data - opening stock'),
(15,'Out',12,NOW() - INTERVAL 5 DAY - INTERVAL 105 MINUTE,NULL,'Used in order','Sample data'),
(15,'Out',8,NOW() - INTERVAL 2 DAY - INTERVAL 105 MINUTE,NULL,'Sample','Sample data'),
(16,'In',36,NOW() - INTERVAL 11 DAY,'MugSource Ltd.',NULL,'Sample data - opening stock'),
(16,'Out',6,NOW() - INTERVAL 3 DAY - INTERVAL 112 MINUTE,NULL,'Used in order','Sample data'),
(17,'In',15,NOW() - INTERVAL 7 DAY,'BagCraft',NULL,'Sample data - opening stock'),
(17,'Out',5,NOW() - INTERVAL 4 DAY - INTERVAL 119 MINUTE,NULL,'Used in order','Sample data'),
(18,'In',40,NOW() - INTERVAL 6 DAY,'Blank Apparel Co.',NULL,'Sample data - opening stock'),
(19,'In',10,NOW() - INTERVAL 6 DAY,'Local hardware',NULL,'Sample data - opening stock'),
(19,'Out',2,NOW() - INTERVAL 2 DAY - INTERVAL 133 MINUTE,NULL,'Used in order','Sample data'),
(20,'In',6,NOW() - INTERVAL 8 DAY,'PaperWorks',NULL,'Sample data - opening stock'),
(21,'In',3,NOW() - INTERVAL 13 DAY,'Local hardware',NULL,'Sample data - opening stock');
