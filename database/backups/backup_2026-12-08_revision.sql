-- MariaDB dump 10.19  Distrib 10.4.32-MariaDB, for Win64 (AMD64)
--
-- Host: localhost    Database: sublimationinventory
-- ------------------------------------------------------
-- Server version	10.4.32-MariaDB

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!40101 SET NAMES utf8mb4 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;

--
-- Current Database: `sublimationinventory`
--

CREATE DATABASE /*!32312 IF NOT EXISTS*/ `sublimationinventory` /*!40100 DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci */;

USE `sublimationinventory`;

--
-- Table structure for table `items`
--

DROP TABLE IF EXISTS `items`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `items` (
  `ItemId` int(11) NOT NULL AUTO_INCREMENT,
  `Name` varchar(100) NOT NULL,
  `Category` varchar(50) DEFAULT NULL,
  `Unit` varchar(20) DEFAULT NULL,
  `ReorderThreshold` int(11) NOT NULL DEFAULT 0,
  `UnitCost` decimal(18,2) NOT NULL DEFAULT 0.00,
  PRIMARY KEY (`ItemId`),
  KEY `IX_Items_Name` (`Name`)
) ENGINE=InnoDB AUTO_INCREMENT=22 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `items`
--

LOCK TABLES `items` WRITE;
/*!40000 ALTER TABLE `items` DISABLE KEYS */;
INSERT INTO `items` VALUES (1,'Gildan White T-Shirt (S)','Blank Shirt','pcs',20,3.50),(2,'Gildan White T-Shirt (M)','Blank Shirt','pcs',20,3.50),(3,'Gildan White T-Shirt (L)','Blank Shirt','pcs',20,3.50),(4,'Gildan White T-Shirt (XL)','Blank Shirt','pcs',15,3.75),(5,'Polyester Jersey (M)','Blank Shirt','pcs',10,5.00),(6,'Polyester Jersey (L)','Blank Shirt','pcs',10,5.00),(7,'Sublimation Ink - Cyan','Ink','liter',2,28.00),(8,'Sublimation Ink - Magenta','Ink','liter',2,28.00),(9,'Sublimation Ink - Yellow','Ink','liter',2,28.00),(10,'Sublimation Ink - Black','Ink','liter',2,28.00),(11,'Transfer Paper A4','Transfer Paper','roll',5,15.00),(12,'Transfer Paper A3','Transfer Paper','roll',5,22.00),(13,'Heat Transfer Vinyl - White','Vinyl','roll',3,18.00),(14,'Heat Transfer Vinyl - Black','Vinyl','roll',3,18.00),(15,'11oz Mug Blank','Mug Blank','pcs',24,1.80),(16,'15oz Mug Blank','Mug Blank','pcs',12,2.40),(17,'Polyester Tote Bag','Blank Bag','pcs',15,2.25),(18,'Mouse Pad Blank','Blank Other','pcs',10,1.50),(19,'Heat Resistant Tape','Consumable','roll',6,2.00),(20,'Butcher Paper','Consumable','roll',4,8.00),(21,'Teflon Sheet','Consumable','pcs',2,6.50);
/*!40000 ALTER TABLE `items` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `settings`
--

DROP TABLE IF EXISTS `settings`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `settings` (
  `SettingKey` varchar(64) NOT NULL,
  `SettingValue` varchar(500) DEFAULT NULL,
  PRIMARY KEY (`SettingKey`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `settings`
--

LOCK TABLES `settings` WRITE;
/*!40000 ALTER TABLE `settings` DISABLE KEYS */;
/*!40000 ALTER TABLE `settings` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `stocktransactions`
--

DROP TABLE IF EXISTS `stocktransactions`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `stocktransactions` (
  `TransactionId` int(11) NOT NULL AUTO_INCREMENT,
  `ItemId` int(11) NOT NULL,
  `Type` varchar(3) NOT NULL,
  `Quantity` int(11) NOT NULL,
  `TransactionDate` datetime NOT NULL,
  `Source` varchar(200) DEFAULT NULL,
  `Reason` varchar(200) DEFAULT NULL,
  `Notes` varchar(500) DEFAULT NULL,
  PRIMARY KEY (`TransactionId`),
  KEY `IX_Tx_ItemId` (`ItemId`),
  KEY `IX_Tx_Date` (`TransactionDate`),
  CONSTRAINT `FK_Tx_Item` FOREIGN KEY (`ItemId`) REFERENCES `items` (`ItemId`)
) ENGINE=InnoDB AUTO_INCREMENT=41 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `stocktransactions`
--

LOCK TABLES `stocktransactions` WRITE;
/*!40000 ALTER TABLE `stocktransactions` DISABLE KEYS */;
INSERT INTO `stocktransactions` VALUES (1,1,'In',60,'2026-11-26 14:04:50','Blank Apparel Co.',NULL,'Sample data - opening stock'),(2,1,'Out',10,'2026-12-03 13:57:50',NULL,'Used in order','Sample data'),(3,1,'Out',5,'2026-12-06 13:57:50',NULL,'Used in order','Sample data'),(4,2,'In',92,'2026-11-26 14:04:50','Blank Apparel Co.',NULL,'Sample data - opening stock'),(5,2,'Out',12,'2026-12-04 13:50:50',NULL,'Used in order','Sample data'),(6,3,'In',40,'2026-11-26 14:04:50','Blank Apparel Co.',NULL,'Sample data - opening stock'),(7,3,'Out',20,'2026-12-02 13:43:50',NULL,'Used in order','Sample data'),(8,3,'Out',5,'2026-12-07 13:43:50',NULL,'Sample','Sample data'),(9,4,'In',15,'2026-11-26 14:04:50','Blank Apparel Co.',NULL,'Sample data - opening stock'),(10,4,'Out',9,'2026-12-05 13:36:50',NULL,'Used in order','Sample data'),(11,5,'In',30,'2026-11-28 14:04:50','Jersey Supply PH',NULL,'Sample data - opening stock'),(12,5,'Out',5,'2026-12-06 13:29:50',NULL,'Used in order','Sample data'),(13,6,'In',10,'2026-11-28 14:04:50','Jersey Supply PH',NULL,'Sample data - opening stock'),(14,6,'Out',8,'2026-12-03 13:22:50',NULL,'Used in order','Sample data'),(15,6,'Out',2,'2026-12-07 13:22:50',NULL,'Damaged','Sample data'),(16,7,'In',6,'2026-11-29 14:04:50','InkPro Trading',NULL,'Sample data - opening stock'),(17,7,'Out',1,'2026-12-05 13:15:50',NULL,'Used in order','Sample data'),(18,8,'In',3,'2026-11-29 14:04:50','InkPro Trading',NULL,'Sample data - opening stock'),(19,8,'Out',2,'2026-12-04 13:08:50',NULL,'Used in order','Sample data'),(20,9,'In',4,'2026-11-29 14:04:50','InkPro Trading',NULL,'Sample data - opening stock'),(21,10,'In',4,'2026-11-29 14:04:50','InkPro Trading',NULL,'Sample data - opening stock'),(22,10,'Out',2,'2026-12-06 12:54:50',NULL,'Used in order','Sample data'),(23,11,'In',17,'2026-11-30 14:04:50','PaperWorks',NULL,'Sample data - opening stock'),(24,11,'Out',3,'2026-12-02 12:47:50',NULL,'Used in order','Sample data'),(25,11,'Out',2,'2026-12-07 12:47:50',NULL,'Used in order','Sample data'),(26,12,'In',6,'2026-11-30 14:04:50','PaperWorks',NULL,'Sample data - opening stock'),(27,12,'Out',2,'2026-12-05 12:40:50',NULL,'Used in order','Sample data'),(28,13,'In',6,'2026-12-01 14:04:50','Vinyl Depot',NULL,'Sample data - opening stock'),(29,15,'In',120,'2026-11-27 14:04:50','MugSource Ltd.',NULL,'Sample data - opening stock'),(30,15,'Out',12,'2026-12-03 12:19:50',NULL,'Used in order','Sample data'),(31,15,'Out',8,'2026-12-06 12:19:50',NULL,'Sample','Sample data'),(32,16,'In',36,'2026-11-27 14:04:50','MugSource Ltd.',NULL,'Sample data - opening stock'),(33,16,'Out',6,'2026-12-05 12:12:50',NULL,'Used in order','Sample data'),(34,17,'In',15,'2026-12-01 14:04:50','BagCraft',NULL,'Sample data - opening stock'),(35,17,'Out',5,'2026-12-04 12:05:50',NULL,'Used in order','Sample data'),(36,18,'In',40,'2026-12-02 14:04:50','Blank Apparel Co.',NULL,'Sample data - opening stock'),(37,19,'In',10,'2026-12-02 14:04:50','Local hardware',NULL,'Sample data - opening stock'),(38,19,'Out',2,'2026-12-06 11:51:50',NULL,'Used in order','Sample data'),(39,20,'In',6,'2026-11-30 14:04:50','PaperWorks',NULL,'Sample data - opening stock'),(40,21,'In',3,'2026-11-25 14:04:50','Local hardware',NULL,'Sample data - opening stock');
/*!40000 ALTER TABLE `stocktransactions` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `users`
--

DROP TABLE IF EXISTS `users`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `users` (
  `UserId` int(11) NOT NULL AUTO_INCREMENT,
  `Username` varchar(50) NOT NULL,
  `PasswordHash` varchar(200) NOT NULL,
  `FullName` varchar(100) DEFAULT NULL,
  `Role` varchar(20) NOT NULL DEFAULT 'Admin',
  PRIMARY KEY (`UserId`),
  UNIQUE KEY `UQ_Users_Username` (`Username`)
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `users`
--

LOCK TABLES `users` WRITE;
/*!40000 ALTER TABLE `users` DISABLE KEYS */;
INSERT INTO `users` VALUES (1,'Inventory','z1OM/vp5NRX4c9D9PUahcw==:XCh2FlPJ74gUxZDUe3g7QUs9Eb+UKGrglDWjgueMZJM=','Inventory','Admin'),(2,'Cashier','ncajZ1fX4mhN37qKnO73zg==:Zoc1bIL5ca1KWdOcq5rVfxGqeJ2+lLBBIc5XLpd5IAk=','Cashier','Cashier');
/*!40000 ALTER TABLE `users` ENABLE KEYS */;
UNLOCK TABLES;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2026-12-08 14:08:00
