
/* eslint-disable react-hooks/set-state-in-effect */
/* eslint-disable @typescript-eslint/no-explicit-any */

import { useEffect, useState } from "react";
import {
  Card,
  Row,
  Col,
  Statistic,
  Table,
  Tag,
  Spin,
  Alert,
  Button,
  Typography,
  Space,
  Progress,
  Tooltip,
} from "antd";

import {ReloadOutlined, DownloadOutlined, } from "@ant-design/icons";
import { getStats, type DashboardStats } from "../api/client";

const { Title, Text } = Typography;

// Format milliseconds into seconds or minutes
const formatDuration = (ms?: number) => {
  if (ms == null || !Number.isFinite(ms)) return "-";

  if (ms < 1000) {
    return `${ms} ms`;
  }

  const totalSeconds = ms / 1000;

  if (totalSeconds < 60) {
    return `${totalSeconds.toFixed(2)} sec`;
  }

  const minutes = Math.floor(totalSeconds / 60);
  const seconds = Math.round(totalSeconds % 60);

  if (seconds === 60) {
    return `${minutes + 1} min`;
  }

  return seconds > 0
    ? `${minutes} min ${seconds} sec`
    : `${minutes} min`;
};

export default function Dashboard() {
  const [stats, setStats] = useState<DashboardStats | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = async () => {
    setLoading(true);
    setError(null);

    try {
      setStats(await getStats());
      
    } catch (e: any) {
      setError(e.message || "Failed to load dashboard statistics");
    } finally {
      setLoading(false);
    }
  };
  const redirectToTestingPage = () => {
      window.open("/testing", "_blank");
  };

  useEffect(() => {
    load();

    const t = setInterval(load, 15000);

    return () => clearInterval(t);
  }, []);

  if (loading && !stats) {
    return (
      <div
        style={{
          display: "flex",
          justifyContent: "center",
          alignItems: "center",
          minHeight: 300,
        }}
      >
        <Spin size="large" tip="Loading dashboard..." />
      </div>
    );
  }

  if (error && !stats) {
    return (
      <div style={{ padding: 24 }}>
        <Alert
          type="error"
          showIcon
          message="Unable to load dashboard"
          description={error}
          action={<Button onClick={load}>Retry</Button>}
        />
      </div>
    );
  }

  const totalExtractions = stats?.totalExtractions ?? 0;
  const plateCount = stats?.plateCount ?? 0;
  const mulkiyaCount = stats?.mulkiyaCount ?? 0;
  const genericDocCount = stats?.genericDocCount ?? 0;
  const reviewPending = stats?.reviewPending ?? 0;
  const avgConfidence = (stats?.avgConfidence ?? 0) * 100;

  const statCards = [
    {
      title: "Total Extractions",
      value: totalExtractions,
      color: "#1677ff",
    },
    {
      title: "Number Plates",
      value: plateCount,
      color: "#08979c",
    },
    {
      title: "Mulkiyas",
      value: mulkiyaCount,
      color: "#722ed1",
    },
    {
      title: "Other Documents",
      value: genericDocCount,
      color: "#d48806",
    },
    {
      title: "Avg Confidence",
      value: Number(avgConfidence.toFixed(1)),
      suffix: "%",
      color: "#389e0d",
    },
    {
      title: "Pending Review",
      value: reviewPending,
      color: "#cf1322",
    },
  ];

const escapeCSV = (value: unknown): string => {
  const text = String(value ?? "");
  return `"${text.replace(/"/g, '""')}"`;
};

const downloadCSV = (records: any[]) => {
  if (!records || records.length === 0) {
    return;
  }

  const headers = [
    "File Name",
    "Document Type",
    "Status",
    "Confidence",
    "Review",
    "Duration",
    "Date & Time",
  ];

  const rows = records.map((record) => [
    record.fileName || "-",
    record.docType || "Unknown",
    record.status || "Unknown",
    `${((record.confidence ?? 0) * 100).toFixed(2)}%`,
    record.reviewRequired ? "Needs Review" : "OK",
    formatDuration(record.durationMs),
    record.createdAt
      ? new Date(record.createdAt).toLocaleString()
      : "-",
  ]);

  const csvContent = [
    headers.map(escapeCSV).join(","),
    ...rows.map((row) => row.map(escapeCSV).join(",")),
  ].join("\r\n");

  // Add BOM for proper Excel UTF-8 compatibility
  const blob = new Blob(["\uFEFF" + csvContent], {
    type: "text/csv;charset=utf-8;",
  });

  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");

  const timestamp = new Date()
    .toISOString()
    .replace(/[:.]/g, "-");

  link.href = url;
  link.download = `document-extractions-${timestamp}.csv`;

  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);

  URL.revokeObjectURL(url);
};

  return (
    <div
      style={{
        minHeight: "100vh",
        background: "#f0f2f5",
        padding: "28px",
        borderRadius: 12,
      }}
    >
      {/* Dashboard Header */}
      <div
        style={{
          display: "flex",
          justifyContent: "space-between",
          alignItems: "center",
          flexWrap: "wrap",
          gap: 16,
          marginBottom: 28,
        }}
      >
        <div>
          <Title level={2} style={{ margin: 0, color: "#1f2937" }}>
            Dashboard
          </Title>

          <Text style={{ color: "#7b8493", fontSize: 14 }}>
            Monitor document extractions and processing performance
          </Text>
        </div>

        <Space size={12}>
          <Tag color="processing" style={{ padding: "5px 10px" }}>
            Auto-refresh: 15 sec
          </Tag>

          <Button
            type="primary"
            icon={<ReloadOutlined />}
            onClick={load}
            loading={loading}
            style={{
              height: 38,
              borderRadius: 7,
              paddingInline: 18,
            }}
          >
            Refresh
          </Button>
          <Button
            type="dashed"
            onClick={redirectToTestingPage}
            loading={loading}
            style={{
              height: 38,
              borderRadius: 7,
              paddingInline: 18,
              color: "#f0f0f0",
              borderColor: "#722ED1",
              backgroundColor: "#34545a",
              fontWeight: 500,
            }}
          >
            New Testing
          </Button>
        </Space>
      </div>

      {/* Refresh Error */}
      {error && (
        <Alert
          type="warning"
          showIcon
          message="Refresh failed"
          description={error}
          closable
          style={{ marginBottom: 20, borderRadius: 8 }}
        />
      )}

      {/* Statistics Cards */}
      <Row gutter={[18, 18]}>
        {statCards.map((item) => (
          <Col xs={12} sm={8} lg={4} key={item.title}>
            <Card
              bordered={false}
              hoverable
              style={{
                height: "100%",
                borderRadius: 12,
                background: "#ffffff",
                borderTop: `3px solid ${item.color}`,
                boxShadow: "0 3px 12px rgba(0,0,0,0.045)",
              }}
              styles={{
                body: {
                  padding: "22px 18px",
                },
              }}
            >
              <Text
                style={{
                  color: "#7b8493",
                  fontSize: 13,
                  fontWeight: 500,
                }}
              >
                {item.title}
              </Text>

              <Statistic
                value={item.value}
                suffix={item.suffix}
                valueStyle={{
                  fontSize: 29,
                  fontWeight: 650,
                  color: "#263445",
                  marginTop: 12,
                }}
              />
            </Card>
          </Col>
        ))}
      </Row>

      {/* Recent Extractions */}
      <Card
        title={
          <Title
            level={4}
            style={{
              margin: 0,
              color: "#263445",
            }}
          >
            Recent Extractions
          </Title>
        }
        // extra={<Tag color="blue">{stats?.recent?.length ?? 0} Records</Tag>}

        extra={
          <Space size={12}>
            <Tag color="blue">{stats?.recent?.length ?? 0} Records</Tag>

            <Button
              type="primary"
              icon={<DownloadOutlined />}
              onClick={() => downloadCSV(stats?.recent ?? [])}
              disabled={!stats?.recent?.length}
            >
              Download CSV
            </Button>
          </Space>
        }
        bordered={false}
        style={{
          marginTop: 28,
          borderRadius: 12,
          background: "#ffffff",
          boxShadow: "0 3px 12px rgba(0,0,0,0.045)",
        }}
        styles={{
          header: {
            padding: "18px 22px",
            borderBottom: "1px solid #edf0f4",
          },
          body: {
            padding: 0,
          },
        }}
      >
        <Table
          rowKey="id"
          size="middle"
          pagination={false}
          scroll={{ x: 850 }}
          dataSource={stats?.recent ?? []}
          onRow={(record) => ({
            onClick: () => {
              window.location.href = `/testing?id=${encodeURIComponent(record.id)}`;
            },
            style: {
              cursor: "pointer",
            },
          })}
          columns={[
            {
              title: "File Name",
              dataIndex: "fileName",
              key: "fileName",
              render: (v: string) => (
                <Text strong style={{ color: "#344054" }}>
                  {v || "-"}
                </Text>
              ),
            },
            {
              title: "Document Type",
              dataIndex: "docType",
              key: "docType",
              render: (v: string) => {
                const color =
                  v === "Plate" ? "blue" : v === "Mulkiya" ? "purple" : "green";

                return <Tag color={color}>{v || "Unknown"}</Tag>;
              },
            },
            {
              title: "Status",
              dataIndex: "status",
              key: "status",
              render: (v: string) => (
                <Tag color={v === "Extracted" ? "success" : "error"}>
                  {v || "Unknown"}
                </Tag>
              ),
            },
            {
              title: "Confidence",
              dataIndex: "confidence",
              key: "confidence",
              render: (v: number) => {
                const percentage = (v ?? 0) * 100;

                const color =
                  percentage >= 85
                    ? "#389e0d"
                    : percentage >= 60
                      ? "#d48806"
                      : "#cf1322";

                return (
                  <Tooltip title={`${percentage.toFixed(2)}% confidence`}>
                    <Space size={8}>
                      <Progress
                        percent={Math.min(100, Math.max(0, percentage))}
                        size="small"
                        showInfo={false}
                        strokeColor={color}
                        style={{ width: 65, margin: 0 }}
                      />

                      <Text
                        style={{
                          color,
                          fontWeight: 600,
                        }}
                      >
                        {percentage.toFixed(1)}%
                      </Text>
                    </Space>
                  </Tooltip>
                );
              },
            },
            {
              title: "Review",
              dataIndex: "reviewRequired",
              key: "reviewRequired",
              render: (v: boolean) =>
                v ? (
                  <Tag color="warning">Needs Review</Tag>
                ) : (
                  <Tag color="success">OK</Tag>
                ),
            },
            {
              title: "Duration",
              dataIndex: "durationMs",
              key: "durationMs",
              render: (v: number) => (
                <Text
                  type="secondary"
                  style={{ fontVariantNumeric: "tabular-nums" }}
                >
                  {formatDuration(v)}
                </Text>
              ),
            },
            {
              title: "Date & Time",
              dataIndex: "createdAt",
              key: "createdAt",
              render: (v: string) =>
                v ? (
                  <Text type="secondary">{new Date(v).toLocaleString()}</Text>
                ) : (
                  "-"
                ),
            },
          ]}
        />
      </Card>
    </div>
  );
}
