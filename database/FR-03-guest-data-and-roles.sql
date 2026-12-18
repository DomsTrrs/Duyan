-- Run in MySQL Workbench against the Duyan database.
-- One-time schema update: creates the role lookup and moves existing role labels to User.role_id.
CREATE TABLE IF NOT EXISTS `Roles` (
    `role_id` INT NOT NULL AUTO_INCREMENT,
    `role_name` VARCHAR(30) NOT NULL,
    PRIMARY KEY (`role_id`),
    UNIQUE KEY `UX_Roles_role_name` (`role_name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT IGNORE INTO `Roles` (`role_id`, `role_name`) VALUES
    (1, 'Platform Admin'), (2, 'Hotel Manager'), (3, 'Hotel Staff');

ALTER TABLE `User` ADD COLUMN `role_id` INT NOT NULL DEFAULT 3;
UPDATE `User` u JOIN `Roles` r ON r.`role_name` = u.`role`
SET u.`role_id` = r.`role_id`;
ALTER TABLE `User` ADD INDEX `IX_User_role_id` (`role_id`);
ALTER TABLE `User` ADD CONSTRAINT `FK_User_Roles_role_id`
    FOREIGN KEY (`role_id`) REFERENCES `Roles` (`role_id`) ON DELETE RESTRICT;
ALTER TABLE `User` DROP COLUMN `role`;

-- GuestPreference is one record per guest. Create it if this installation
-- predates the model, then attach it to Guest with cascading guest deletion.
CREATE TABLE IF NOT EXISTS `GuestPreference` (
    `guest_id` INT NOT NULL,
    `preference` VARCHAR(1000) NOT NULL DEFAULT '',
    `special_requests` VARCHAR(2000) NOT NULL DEFAULT '',
    `created_at` DATETIME(6) NOT NULL,
    PRIMARY KEY (`guest_id`),
    CONSTRAINT `FK_GuestPreference_Guest_guest_id`
        FOREIGN KEY (`guest_id`) REFERENCES `Guest` (`Guest_Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Add the GuestPreference foreign key when the table already existed without it.
SET @guest_preference_fk_exists = (
    SELECT COUNT(*)
    FROM information_schema.REFERENTIAL_CONSTRAINTS
    WHERE CONSTRAINT_SCHEMA = DATABASE()
      AND CONSTRAINT_NAME = 'FK_GuestPreference_Guest_guest_id'
);
SET @guest_preference_fk_sql = IF(
    @guest_preference_fk_exists = 0,
    'ALTER TABLE `GuestPreference` ADD CONSTRAINT `FK_GuestPreference_Guest_guest_id` FOREIGN KEY (`guest_id`) REFERENCES `Guest` (`Guest_Id`) ON DELETE CASCADE',
    'SELECT 1'
);
PREPARE guest_preference_fk_stmt FROM @guest_preference_fk_sql;
EXECUTE guest_preference_fk_stmt;
DEALLOCATE PREPARE guest_preference_fk_stmt;
