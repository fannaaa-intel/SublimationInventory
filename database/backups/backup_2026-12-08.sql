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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `stocktransactions`
--

LOCK TABLES `stocktransactions` WRITE;
/*!40000 ALTER TABLE `stocktransactions` DISABLE KEYS */;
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
  PRIMARY KEY (`UserId`),
  UNIQUE KEY `UQ_Users_Username` (`Username`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `users`
--

LOCK TABLES `users` WRITE;
/*!40000 ALTER TABLE `users` DISABLE KEYS */;
INSERT INTO `users` VALUES (1,'Inventory','z1OM/vp5NRX4c9D9PUahcw==:XCh2FlPJ74gUxZDUe3g7QUs9Eb+UKGrglDWjgueMZJM=','Inventory');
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

-- Dump completed on 2026-12-08 13:53:42
