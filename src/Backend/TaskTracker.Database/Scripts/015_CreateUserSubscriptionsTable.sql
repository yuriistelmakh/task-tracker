CREATE TABLE Subscriptions (
	Id INT PRIMARY KEY IDENTITY(1,1),
	UserId INT NOT NULL,
	SubscriptionTypeId INT NOT NULL,
	StripeCustomerId NVARCHAR(255) NOT NULL,
	StripeSubscriptionId NVARCHAR(255) NULL,
	Status TINYINT NOT NULL DEFAULT 0,
	CurrentPeriodEnd DATETIME2 NULL,

	CONSTRAINT FK_Subscriptions_Users FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
	CONSTRAINT FK_Subscriptions_SubscriptionTypes FOREIGN KEY (SubscriptionTypeId) REFERENCES SubscriptionTypes(Id)
);

CREATE INDEX IX_Subscriptions_UserId ON Subscriptions(UserId);
CREATE INDEX IX_Subscriptions_StripeCustomerId ON Subscriptions(StripeCustomerId);