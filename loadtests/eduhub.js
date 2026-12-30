import http from 'k6/http';
import { check } from 'k6';

const baseUrl = (__ENV.BASE_URL || 'https://localhost:7207').replace(/\/$/, '');
const maxRate = Number(__ENV.MAX_RATE || 500);
const routes = ['/health', '/api/study-years', '/api/study-years/1'];

export const options = {
  insecureSkipTLSVerify: true,
  scenarios: {
    api_read_load: {
      executor: 'ramping-arrival-rate',
      startRate: Math.min(10, maxRate),
      timeUnit: '1s',
      preAllocatedVUs: 20,
      maxVUs: 100,
      stages: [
        { duration: '15s', target: Math.round(maxRate * 0.05) },
        { duration: '15s', target: Math.round(maxRate * 0.2) },
        { duration: '15s', target: Math.round(maxRate * 0.5) },
        { duration: '15s', target: maxRate },
        { duration: '15s', target: 0 },
      ],
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],
    http_req_duration: ['p(95)<500'],
  },
};

export default function () {
  const path = routes[Math.floor(Math.random() * routes.length)];
  const response = http.get(`${baseUrl}${path}`, {
    tags: { endpoint: path },
    timeout: '10s',
  });

  check(response, {
    [`${path} returns HTTP 200`]: (res) => res.status === 200,
  });
}
